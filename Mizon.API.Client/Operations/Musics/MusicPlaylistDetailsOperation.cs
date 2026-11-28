namespace Mizon.API.Client.Operations.Musics;

public sealed class MusicPlaylistDetailsOperation : MizonApiRequest<MusicPlaylistDetailsRequest, MusicPlaylistDetailsResponse>
{
    public MusicPlaylistDetailsOperation(MusicPlaylistDetailsRequest request) : base(HttpMethod.POST, Endpoints.Musics.MusicPlaylistDetails, request)
    {
        ClientCacheStrategy = ClientCacheStrategy.Enabled;
        MaximumClientCacheDuration = TimeSpan.FromSeconds(6);
        IsReadOnlyPost = true;
        CompressionMethod = CompressionMethod.None;
        CacheDependencies = ClientCacheDomain.Playlists | ClientCacheDomain.MusicContent | ClientCacheDomain.MusicCounters | ClientCacheDomain.Profiles | ClientCacheDomain.Relationships;
        RequestJsonTypeInfo = MusicLibraryJsonContext.Default.BaseApiRequestMusicPlaylistDetailsRequest;
        ResponseJsonTypeInfo = MusicLibraryJsonContext.Default.BaseApiResponseMusicPlaylistDetailsResponse;
    }
}

