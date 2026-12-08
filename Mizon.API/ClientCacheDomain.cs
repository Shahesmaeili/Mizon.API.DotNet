using System.Numerics;

namespace Mizon.API;

[Flags]
public enum ClientCacheDomain
{
    None = 0,
    MusicContent = 1 << 0,
    MusicCounters = 1 << 1,
    MusicReactions = 1 << 2,
    MusicComments = 1 << 3,
    Playlists = 1 << 4,
    Stories = 1 << 5,
    Profiles = 1 << 6,
    Following = 1 << 7,
    Relationships = 1 << 8,
    Identity = 1 << 9,
    MusicViewHistory = 1 << 10,
    MusicListening = 1 << 11,
    MusicLikes = 1 << 12,
    StoryEngagement = 1 << 13,
}

internal sealed class ClientCacheVersions
{
    private readonly Lock _gate = new();
    private readonly long[] _versions = new long[32];
    private long _generation;

    public long Capture(ClientCacheDomain domains)
    {
        var remaining = (uint)domains;
        if (remaining == 0) return 0;
        lock (_gate)
        {
            var latest = 0L;
            while (remaining != 0)
            {
                latest = Math.Max(latest, _versions[BitOperations.TrailingZeroCount(remaining)]);
                remaining &= remaining - 1;
            }
            return latest;
        }
    }

    public void Invalidate(ClientCacheDomain domains)
    {
        var remaining = (uint)domains;
        if (remaining == 0) return;
        lock (_gate)
        {
            var version = ++_generation;
            while (remaining != 0)
            {
                _versions[BitOperations.TrailingZeroCount(remaining)] = version;
                remaining &= remaining - 1;
            }
        }
    }
}
