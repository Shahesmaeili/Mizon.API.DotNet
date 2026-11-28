namespace Mizon.API.Client.Operations.Musics;

public sealed class MusicPlaylistsOperation : MizonApiRequest<MusicPlaylistsRequest, MusicPlaylistsResponse>
{
    public MusicPlaylistsOperation(MusicPlaylistsRequest request) : base(HttpMethod.POST, Endpoints.Musics.MusicPlaylists, request)
    {
        ClientCacheStrategy = ClientCacheStrategy.Enabled;
        MaximumClientCacheDuration = TimeSpan.FromSeconds(6);
        IsReadOnlyPost = true;
        CompressionMethod = CompressionMethod.None;
        CacheDependencies = ClientCacheDomain.Playlists | ClientCacheDomain.MusicContent;
        RequestJsonTypeInfo = MusicLibraryJsonContext.Default.BaseApiRequestMusicPlaylistsRequest;
        ResponseJsonTypeInfo = MusicLibraryJsonContext.Default.BaseApiResponseMusicPlaylistsResponse;
    }
}
