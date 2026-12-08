namespace Mizon.API.Client.Operations.Musics;

public sealed class MusicViewHistoryOperation : MizonApiRequest<MusicViewTrendRequest, MusicViewHistoryResponse>
{
    public MusicViewHistoryOperation(MusicViewTrendRequest request) : base(HttpMethod.GET, Endpoints.Musics.MusicViewHistory, request)
    {
        if (request.MusicPublicId == Guid.Empty || request.Period is not ("daily" or "monthly" or "yearly"))
            throw new ArgumentException("Specify a track and a supported view period.", nameof(request));
        ClientCacheStrategy = ClientCacheStrategy.Enabled;
        CoalesceCacheMisses = true;
        MaximumClientCacheDuration = TimeSpan.FromSeconds(15);
        RequireServerCacheDeadline = true;
        CacheDependencies = ClientCacheDomain.MusicContent | ClientCacheDomain.MusicViewHistory;
        RequestQueryString = $"?MusicPublicId={request.MusicPublicId:D}&Period={request.Period}";
        RequestJsonTypeInfo = MusicPlaybackJsonContext.Default.BaseApiRequestMusicViewTrendRequest;
        ResponseJsonTypeInfo = MusicPlaybackJsonContext.Default.BaseApiResponseMusicViewHistoryResponse;
    }
}
