namespace Mizon.API.AudioFingerprinting;

public readonly record struct AudioFingerprintPoint(ulong Hash, int Frame);

/// <summary>Extracts versioned acoustic landmarks from consecutive 12 kHz mono float samples.</summary>
public sealed class AudioFingerprintExtractor(Action<AudioFingerprintPoint> emit)
{
    public const int Version = 1;
    public const int SampleRate = 12_000;
    public const int FrameMilliseconds = 20;
    private const int Size = 1024;
    private const int Hop = SampleRate * FrameMilliseconds / 1000;
    private const int LowestBin = 8;
    private const int HighestBin = 385;
    private const int HistoryLength = 64;
    private const int TargetDistance = 36;
    private const int PeaksPerFrame = 3;
    private static readonly int[] Reversed = BuildReversed();
    private static readonly float[] Window = Enumerable.Range(0, Size)
        .Select(index => 0.5f - 0.5f * MathF.Cos(MathF.Tau * index / (Size - 1))).ToArray();
    private static readonly (float Sin, float Cos)[] Twiddles = Enumerable.Range(0, Size / 2)
        .Select(index => MathF.SinCos(-MathF.Tau * index / Size)).ToArray();

    private readonly float[] _samples = new float[Size];
    private readonly float[] _real = new float[Size];
    private readonly float[] _imaginary = new float[Size];
    private readonly float[][] _powers = [new float[Size / 2], new float[Size / 2], new float[Size / 2]];
    private readonly Peak[] _peaks = new Peak[HistoryLength * PeaksPerFrame];
    private readonly byte[] _counts = new byte[HistoryLength];
    private int _filled, _nextFrame;

    public void Append(ReadOnlySpan<float> samples)
    {
        while (!samples.IsEmpty)
        {
            var count = Math.Min(samples.Length, Size - _filled);
            samples[..count].CopyTo(_samples.AsSpan(_filled));
            samples = samples[count..];
            _filled += count;
            if (_filled != Size)
                continue;

            var current = _nextFrame++;
            ComputeSpectrum(_powers[current % 3]);
            if (current >= 2)
                SelectPeaks(current - 1);
            if (current > TargetDistance + 1)
                WriteLandmarks(current - 1 - TargetDistance);

            _samples.AsSpan(Hop).CopyTo(_samples);
            _filled = Size - Hop;
        }
    }

    public void ClearAudio()
    {
        Array.Clear(_samples);
        Array.Clear(_real);
        Array.Clear(_imaginary);
        foreach (var power in _powers)
            Array.Clear(power);
    }

    private void ComputeSpectrum(float[] power)
    {
        for (var index = 0; index < Size; index++)
        {
            var sample = _samples[index];
            _real[Reversed[index]] = (float.IsFinite(sample) ? Math.Clamp(sample, -1, 1) : 0) * Window[index];
        }
        Array.Clear(_imaginary);
        for (var length = 2; length <= Size; length <<= 1)
        {
            var half = length / 2;
            var step = Size / length;
            for (var start = 0; start < Size; start += length)
            for (var index = 0; index < half; index++)
            {
                var (sin, cos) = Twiddles[index * step];
                var even = start + index;
                var odd = even + half;
                var real = _real[odd] * cos - _imaginary[odd] * sin;
                var imaginary = _real[odd] * sin + _imaginary[odd] * cos;
                _real[odd] = _real[even] - real;
                _imaginary[odd] = _imaginary[even] - imaginary;
                _real[even] += real;
                _imaginary[even] += imaginary;
            }
        }
        for (var index = LowestBin - 2; index <= HighestBin + 2; index++)
            power[index] = _real[index] * _real[index] + _imaginary[index] * _imaginary[index];
    }

    private void SelectPeaks(int frame)
    {
        var index = frame % HistoryLength;
        _counts[index] = 0;
        var before = _powers[(frame - 1) % 3];
        var middle = _powers[frame % 3];
        var after = _powers[(frame + 1) % 3];
        var floor = 0.035f;
        for (var bin = LowestBin; bin <= HighestBin; bin++)
            floor = Math.Max(floor, middle[bin] * 0.015f);

        Span<Peak> bands = stackalloc Peak[6];
        bands.Clear();
        for (var bin = LowestBin; bin <= HighestBin; bin++)
        {
            var power = middle[bin];
            if (power < floor || power <= middle[bin - 1] || power < middle[bin + 1] ||
                power <= middle[bin - 2] || power < middle[bin + 2] ||
                power < before[bin] || power <= after[bin])
                continue;
            var band = bin switch { < 21 => 0, < 43 => 1, < 85 => 2, < 141 => 3, < 235 => 4, _ => 5 };
            if (power > bands[band].Power)
                bands[band] = new((ushort)bin, power);
        }

        for (var selected = 0; selected < PeaksPerFrame; selected++)
        {
            var best = 0;
            for (var band = 1; band < bands.Length; band++)
                if (bands[band].Power > bands[best].Power)
                    best = band;
            if (bands[best].Bin == 0)
                break;
            _peaks[index * PeaksPerFrame + _counts[index]++] = bands[best];
            bands[best] = default;
        }
    }

    private void WriteLandmarks(int frame)
    {
        var index = frame % HistoryLength;
        if (_counts[index] == 0)
            return;

        // One high-energy target in each time range avoids oversampling the same transient.
        Span<Target> targets = stackalloc Target[3];
        targets.Clear();
        for (var delta = 5; delta <= TargetDistance; delta++)
        {
            var targetIndex = (frame + delta) % HistoryLength;
            var bucket = delta <= 12 ? 0 : delta <= 23 ? 1 : 2;
            if (_counts[targetIndex] == 0)
                continue;
            var peak = _peaks[targetIndex * PeaksPerFrame];
            if (peak.Power > targets[bucket].Peak.Power)
                targets[bucket] = new(peak, delta);
        }

        for (var offset = 0; offset < _counts[index]; offset++)
        {
            var anchor = _peaks[index * PeaksPerFrame + offset].Bin;
            for (var first = 0; first < targets.Length - 1; first++)
            for (var second = first + 1; second < targets.Length; second++)
            {
                var a = targets[first];
                var b = targets[second];
                if (a.Delta == 0 || b.Delta == 0)
                    continue;
                // Three frequencies and two relative times give the catalog far more selectivity than pairs.
                var hash = ((ulong)(anchor / 2) << 26) | ((ulong)(a.Peak.Bin / 2) << 18) |
                    ((ulong)(b.Peak.Bin / 2) << 10) | ((ulong)((a.Delta + 1) / 2) << 5) | (uint)((b.Delta + 1) / 2);
                emit(new(hash, frame));
            }
        }
    }

    private static int[] BuildReversed()
    {
        var result = new int[Size];
        for (var index = 1; index < Size; index++)
            result[index] = (result[index >> 1] >> 1) | ((index & 1) * (Size / 2));
        return result;
    }

    private readonly record struct Peak(ushort Bin, float Power);
    private readonly record struct Target(Peak Peak, int Delta);
}
