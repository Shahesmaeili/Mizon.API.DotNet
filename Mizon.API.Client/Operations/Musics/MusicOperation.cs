namespace Mizon.API.Client.Operations.Musics;

public sealed class MusicOperation : MizonApiRequest<MusicRequest, MusicResponse>
{
    public MusicOperation(MusicRequest request) : base(HttpMethod.GET, Endpoints.Musics.MUSIC, request)
    {
        ClientCacheStrategy = ClientCacheStrategy.Enabled;
        CoalesceCacheMisses = true;
        MaximumClientCacheDuration = TimeSpan.FromSeconds(7);
        CacheDependencies = ClientCacheDomain.MusicContent | ClientCacheDomain.MusicCounters;
        RequestQueryString = $"?MusicPublicId={request.MusicPublicId:D}";
        RequestJsonTypeInfo = SearchJsonContext.Default.BaseApiRequestMusicRequest;
        ResponseJsonTypeInfo = SearchJsonContext.Default.BaseApiResponseMusicResponse;
    }
}
