namespace Mizon.API.Client.Operations.Musics;

public sealed class MusicAlbumDetailsOperation : MizonApiRequest<MusicAlbumDetailsRequest, MusicAlbumDetailsResponse>
{
    public MusicAlbumDetailsOperation(MusicAlbumDetailsRequest request) : base(HttpMethod.GET, Endpoints.Musics.MusicAlbumDetails, request)
    {
        ClientCacheStrategy = ClientCacheStrategy.Enabled;
        MaximumClientCacheDuration = TimeSpan.FromMinutes(2);
        RequireServerCacheDeadline = true;
        CacheDependencies = ClientCacheDomain.MusicContent | ClientCacheDomain.MusicLikes | ClientCacheDomain.Profiles;
        RequestQueryString = $"?AlbumPublicId={request.AlbumPublicId:D}&Page={request.Page}";
        RequestJsonTypeInfo = MusicCatalogJsonContext.Default.BaseApiRequestMusicAlbumDetailsRequest;
        ResponseJsonTypeInfo = MusicCatalogJsonContext.Default.BaseApiResponseMusicAlbumDetailsResponse;
    }
}
