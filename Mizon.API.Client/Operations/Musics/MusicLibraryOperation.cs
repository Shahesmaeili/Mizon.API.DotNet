namespace Mizon.API.Client.Operations.Musics;

public sealed class MusicLibraryOperation : MizonApiRequest<MusicLibraryRequest, MusicLibraryResponse>
{
    public MusicLibraryOperation(MusicLibraryRequest request) : base(HttpMethod.POST, Endpoints.Musics.MusicLibrary, request)
    {
        ClientCacheStrategy = ClientCacheStrategy.Enabled;
        MaximumClientCacheDuration = TimeSpan.FromSeconds(6);
        IsReadOnlyPost = true;
        CompressionMethod = CompressionMethod.None;
        CacheDependencies = ClientCacheDomain.Playlists | ClientCacheDomain.MusicContent;
        RequestJsonTypeInfo = MusicLibraryJsonContext.Default.BaseApiRequestMusicLibraryRequest;
        ResponseJsonTypeInfo = MusicLibraryJsonContext.Default.BaseApiResponseMusicLibraryResponse;
    }
}

