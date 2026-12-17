namespace Mizon.API.AudioFingerprinting;

public sealed class MelodyPitchExtractor
{
    public const int Version = 1;
    public const int SampleRate = 12_000;
    public const int FrameMilliseconds = 40;
    private const int Hop = SampleRate * FrameMilliseconds / 1000;
    private const int Window = Hop * 2;
    private const int MaxLag = 160;
    private readonly float[] _samples = new float[Window];
    private int _count;

    public void Add(ReadOnlySpan<float> samples, List<int> output)
    {
        while (!samples.IsEmpty)
        {
            int length = Math.Min(samples.Length, Window - _count);
            samples[..length].CopyTo(_samples.AsSpan(_count));
            _count += length;
            samples = samples[length..];
            if (_count != Window)
                continue;
            output.Add(Estimate());
            _samples.AsSpan(Hop).CopyTo(_samples);
            _count -= Hop;
        }
    }

    private int Estimate()
    {
        float energy = 0;
        foreach (float sample in _samples)
            energy += sample * sample;
        if (energy < Window * 0.000001f)
            return 0;

        Span<float> difference = stackalloc float[MaxLag + 1];
        difference[0] = 1;
        float sum = 0;
        for (int lag = 1; lag <= MaxLag; lag++)
        {
            float delta = 0;
            for (int i = 0; i < Window - MaxLag; i++)
            {
                float value = _samples[i] - _samples[i + lag];
                delta += value * value;
            }
            sum += delta;
            difference[lag] = sum > 0 ? delta * lag / sum : 1;
        }
        for (int lag = 10; lag < MaxLag; lag++)
        {
            if (difference[lag] >= 0.18f)
                continue;
            while (lag < MaxLag - 1 && difference[lag + 1] < difference[lag])
                lag++;
            float left = difference[lag - 1];
            float center = difference[lag];
            float right = difference[lag + 1];
            float curvature = left - 2 * center + right;
            float offset = curvature > 0 ? Math.Clamp((left - right) / (2 * curvature), -0.5f, 0.5f) : 0;
            return (int)MathF.Round(6900 + 1200 * MathF.Log2(SampleRate / (440 * (lag + offset))));
        }
        return 0;
    }
}
