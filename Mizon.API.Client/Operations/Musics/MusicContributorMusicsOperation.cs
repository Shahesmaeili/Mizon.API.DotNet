namespace Mizon.API.Client.Operations.Musics;

public sealed class MusicContributorMusicsOperation : MizonApiRequest<MusicContributorMusicsRequest, MusicTabMusicsResponse>
{
    public MusicContributorMusicsOperation(MusicContributorMusicsRequest request) : base(HttpMethod.GET, Endpoints.Musics.MusicContributorMusics, request)
    {
        ClientCacheStrategy = ClientCacheStrategy.Enabled;
        MaximumClientCacheDuration = TimeSpan.FromSeconds(12);
        CacheDependencies = ClientCacheDomain.MusicContent | ClientCacheDomain.MusicCounters | ClientCacheDomain.Profiles;
        RequestQueryString = $"?MusicPublicId={request.MusicPublicId:D}";
        RequestJsonTypeInfo = MusicCatalogJsonContext.Default.BaseApiRequestMusicContributorMusicsRequest;
        ResponseJsonTypeInfo = MusicCatalogJsonContext.Default.BaseApiResponseMusicTabMusicsResponse;
    }
}
