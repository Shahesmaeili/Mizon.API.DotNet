namespace Mizon.API.Client.Operations.Musics;

public sealed class MusicAlbumMusicsOperation : MizonApiRequest<MusicAlbumMusicsRequest, MusicTabMusicsResponse>
{
    public MusicAlbumMusicsOperation(MusicAlbumMusicsRequest request) : base(HttpMethod.GET, Endpoints.Musics.MusicAlbumMusics, request)
    {
        ClientCacheStrategy = ClientCacheStrategy.Enabled;
        MaximumClientCacheDuration = TimeSpan.FromSeconds(12);
        CacheDependencies = ClientCacheDomain.MusicContent | ClientCacheDomain.MusicCounters | ClientCacheDomain.Profiles;
        RequestQueryString = $"?MusicPublicId={request.MusicPublicId:D}";
        RequestJsonTypeInfo = MusicCatalogJsonContext.Default.BaseApiRequestMusicAlbumMusicsRequest;
        ResponseJsonTypeInfo = MusicCatalogJsonContext.Default.BaseApiResponseMusicTabMusicsResponse;
    }
}
