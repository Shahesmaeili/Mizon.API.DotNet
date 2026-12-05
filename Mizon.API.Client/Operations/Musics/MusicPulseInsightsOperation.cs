namespace Mizon.API.Client.Operations.Musics;

public sealed class MusicPulseInsightsOperation : MizonApiRequest<MusicInsightRequest, MusicPulseInsightsResponse>
{
    public MusicPulseInsightsOperation(MusicInsightRequest request) : base(HttpMethod.GET, Endpoints.Musics.MusicPulseInsights, request)
    {
        if (request.MusicPublicId == Guid.Empty) throw new ArgumentException("Specify a track.", nameof(request));
        ClientCacheStrategy = ClientCacheStrategy.Enabled;
        MaximumClientCacheDuration = TimeSpan.FromSeconds(60);
        RequireServerCacheDeadline = true;
        CacheDependencies = ClientCacheDomain.MusicContent;
        RequestQueryString = $"?MusicPublicId={request.MusicPublicId:D}";
        RequestJsonTypeInfo = MusicPlaybackJsonContext.Default.BaseApiRequestMusicInsightRequest;
        ResponseJsonTypeInfo = MusicPlaybackJsonContext.Default.BaseApiResponseMusicPulseInsightsResponse;
    }
}
