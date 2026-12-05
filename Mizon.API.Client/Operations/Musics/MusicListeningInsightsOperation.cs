namespace Mizon.API.Client.Operations.Musics;

public sealed class MusicListeningInsightsOperation : MizonApiRequest<MusicInsightRequest, MusicListeningInsightsResponse>
{
    public MusicListeningInsightsOperation(MusicInsightRequest request) : base(HttpMethod.GET, Endpoints.Musics.MusicListeningInsights, request)
    {
        if (request.MusicPublicId == Guid.Empty) throw new ArgumentException("Specify a track.", nameof(request));
        ClientCacheStrategy = ClientCacheStrategy.Enabled;
        MaximumClientCacheDuration = TimeSpan.FromSeconds(15);
        RequireServerCacheDeadline = true;
        CacheDependencies = ClientCacheDomain.MusicContent | ClientCacheDomain.MusicListening;
        RequestQueryString = $"?MusicPublicId={request.MusicPublicId:D}";
        RequestJsonTypeInfo = MusicPlaybackJsonContext.Default.BaseApiRequestMusicInsightRequest;
        ResponseJsonTypeInfo = MusicPlaybackJsonContext.Default.BaseApiResponseMusicListeningInsightsResponse;
    }
}
