using Microsoft.AspNetCore.SignalR.Client;
using System.Runtime.CompilerServices;

namespace Mizon.API;

public sealed record AudioFingerprintBatch(int Sequence, ulong[] Hashes, int[] Frames);

public sealed record AudioRecognitionResult(string Status, AudioRecognitionTrack[] Matches);

public sealed record AudioRecognitionTrack(Guid MusicPublicId, string Title, string? PersianTitle,
    Guid? CoverMediaPublicId, string? Artist, int PositionMilliseconds);

public sealed partial class MizonSocket
{
    public async IAsyncEnumerable<AudioRecognitionResult> RecognizeMusicAsync(
        IAsyncEnumerable<AudioFingerprintBatch> fingerprints,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(fingerprints);
        ThrowIfDisposed();
        var authentication = _mizonApi.ReadAuthentication();
        if (authentication.Token is null)
            throw new InvalidOperationException("An authenticated Mizon session is required for song recognition.");

        using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _lifetimeToken);
        await StartAsync(lifetime.Token).ConfigureAwait(false);
        VerifySession();
        var stream = _hubConnection.StreamAsync<AudioRecognitionResult>("RecognizeMusic",
            AudioFingerprinting.AudioFingerprintExtractor.Version, fingerprints, lifetime.Token);
        try
        {
            await foreach (var result in stream.WithCancellation(lifetime.Token).ConfigureAwait(false))
            {
                VerifySession();
                yield return result;
            }
        }
        finally { await lifetime.CancelAsync().ConfigureAwait(false); }

        void VerifySession()
        {
            if (_mizonApi.ReadAuthentication().Generation != authentication.Generation)
                throw new OperationCanceledException("The authenticated Mizon session changed.", lifetime.Token);
        }
    }
}
