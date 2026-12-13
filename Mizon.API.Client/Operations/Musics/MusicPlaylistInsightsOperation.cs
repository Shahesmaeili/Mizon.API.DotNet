namespace Mizon.API.Client.Operations.Musics;

public sealed class MusicPlaylistInsightsOperation : MizonApiRequest<MusicInsightRequest, MusicPlaylistInsightsResponse>
{
    public MusicPlaylistInsightsOperation(MusicInsightRequest request) : base(HttpMethod.GET, Endpoints.Musics.MusicPlaylistInsights, request)
    {
        if (request.MusicPublicId == Guid.Empty) throw new ArgumentException("Specify a track.", nameof(request));
        ClientCacheStrategy = ClientCacheStrategy.Enabled;
        MaximumClientCacheDuration = TimeSpan.FromSeconds(8);
        RequireServerCacheDeadline = true;
        CacheDependencies = ClientCacheDomain.Playlists | ClientCacheDomain.Relationships | ClientCacheDomain.MusicContent;
        RequestQueryString = $"?MusicPublicId={request.MusicPublicId:D}";
        RequestJsonTypeInfo = MusicPlaybackJsonContext.Default.BaseApiRequestMusicInsightRequest;
        ResponseJsonTypeInfo = MusicPlaybackJsonContext.Default.BaseApiResponseMusicPlaylistInsightsResponse;
    }
}
