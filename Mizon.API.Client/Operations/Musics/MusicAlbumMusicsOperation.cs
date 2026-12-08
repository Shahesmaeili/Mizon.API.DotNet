namespace Mizon.API.Client.Operations.Musics;

public sealed class MusicAlbumMusicsOperation : MizonApiRequest<MusicAlbumMusicsRequest, MusicTabMusicsResponse>
{
    public MusicAlbumMusicsOperation(MusicAlbumMusicsRequest request) : base(HttpMethod.GET, Endpoints.Musics.MusicAlbumMusics, request)
    {
        ClientCacheStrategy = ClientCacheStrategy.Enabled;
        MaximumClientCacheDuration = TimeSpan.FromMinutes(2);
        RequireServerCacheDeadline = true;
        CacheDependencies = ClientCacheDomain.MusicContent | ClientCacheDomain.MusicLikes | ClientCacheDomain.Profiles;
        RequestQueryString = $"?MusicPublicId={request.MusicPublicId:D}";
        RequestJsonTypeInfo = MusicCatalogJsonContext.Default.BaseApiRequestMusicAlbumMusicsRequest;
        ResponseJsonTypeInfo = MusicCatalogJsonContext.Default.BaseApiResponseMusicTabMusicsResponse;
    }
}
