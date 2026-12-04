namespace Mizon.API.Client.Operations.Musics;

public sealed class MusicViewTrendOperation : MizonApiRequest<MusicViewTrendRequest, MusicViewTrendResponse>
{
    public MusicViewTrendOperation(MusicViewTrendRequest request) : base(HttpMethod.GET, Endpoints.Musics.MusicViewTrend, request)
    {
        if (request.MusicPublicId == Guid.Empty || request.Period is not ("daily" or "monthly" or "yearly"))
            throw new ArgumentException("Specify a track and a supported view period.", nameof(request));
        ClientCacheStrategy = ClientCacheStrategy.Enabled;
        MaximumClientCacheDuration = TimeSpan.FromSeconds(15);
        RequireServerCacheDeadline = true;
        CacheDependencies = ClientCacheDomain.MusicContent | ClientCacheDomain.MusicCounters | ClientCacheDomain.MusicComments;
        RequestQueryString = $"?MusicPublicId={request.MusicPublicId:D}&Period={request.Period}";
        RequestJsonTypeInfo = MusicPlaybackJsonContext.Default.BaseApiRequestMusicViewTrendRequest;
        ResponseJsonTypeInfo = MusicPlaybackJsonContext.Default.BaseApiResponseMusicViewTrendResponse;
    }
}
