namespace Mizon.API.Client.Operations.Musics;

public sealed class MusicContributorMusicsOperation : MizonApiRequest<MusicContributorMusicsRequest, MusicTabMusicsResponse>
{
    public MusicContributorMusicsOperation(MusicContributorMusicsRequest request) : base(HttpMethod.GET, Endpoints.Musics.MusicContributorMusics, request)
    {
        ClientCacheStrategy = ClientCacheStrategy.Enabled;
        MaximumClientCacheDuration = TimeSpan.FromMinutes(1);
        RequireServerCacheDeadline = true;
        CacheDependencies = ClientCacheDomain.MusicContent | ClientCacheDomain.MusicLikes | ClientCacheDomain.Profiles;
        RequestQueryString = $"?MusicPublicId={request.MusicPublicId:D}";
        RequestJsonTypeInfo = MusicCatalogJsonContext.Default.BaseApiRequestMusicContributorMusicsRequest;
        ResponseJsonTypeInfo = MusicCatalogJsonContext.Default.BaseApiResponseMusicTabMusicsResponse;
    }
}
