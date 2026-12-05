namespace Mizon.API.Client.Operations.Musics;

public sealed class MusicCommentInsightsOperation : MizonApiRequest<MusicInsightRequest, MusicCommentInsightsResponse>
{
    public MusicCommentInsightsOperation(MusicInsightRequest request) : base(HttpMethod.GET, Endpoints.Musics.MusicCommentInsights, request)
    {
        if (request.MusicPublicId == Guid.Empty) throw new ArgumentException("Specify a track.", nameof(request));
        ClientCacheStrategy = ClientCacheStrategy.Enabled;
        MaximumClientCacheDuration = TimeSpan.FromSeconds(10);
        RequireServerCacheDeadline = true;
        CacheDependencies = ClientCacheDomain.MusicContent | ClientCacheDomain.MusicComments;
        RequestQueryString = $"?MusicPublicId={request.MusicPublicId:D}";
        RequestJsonTypeInfo = MusicPlaybackJsonContext.Default.BaseApiRequestMusicInsightRequest;
        ResponseJsonTypeInfo = MusicPlaybackJsonContext.Default.BaseApiResponseMusicCommentInsightsResponse;
    }
}
