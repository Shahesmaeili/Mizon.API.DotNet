namespace Mizon.API.Client.Operations.Musics;

public sealed class MusicContributorsOperation : MizonApiRequest<MusicContributorRequest, MusicContributorsResponse>
{
    public MusicContributorsOperation(MusicContributorRequest request) : base(HttpMethod.GET, Endpoints.Musics.MusicContributors, request)
    {
        ClientCacheStrategy = ClientCacheStrategy.Enabled;
        MaximumClientCacheDuration = TimeSpan.FromMinutes(2);
        CacheDependencies = ClientCacheDomain.MusicContent | ClientCacheDomain.Profiles;
        RequestQueryString = $"?MusicPublicId={request.MusicPublicId:D}";
        RequestJsonTypeInfo = MusicCatalogJsonContext.Default.BaseApiRequestMusicContributorRequest;
        ResponseJsonTypeInfo = MusicCatalogJsonContext.Default.BaseApiResponseMusicContributorsResponse;
    }
}
