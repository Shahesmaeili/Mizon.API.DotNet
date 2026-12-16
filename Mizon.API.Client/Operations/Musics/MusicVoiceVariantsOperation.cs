namespace Mizon.API.Client.Operations.Musics;

public sealed class MusicVoiceVariantsOperation : MizonApiRequest<MusicInsightRequest, MusicVoiceVariantsResponse>
{
    public MusicVoiceVariantsOperation(MusicInsightRequest request)
        : base(HttpMethod.GET, Endpoints.Musics.MusicVoiceVariants, request)
    {
        if (request.MusicPublicId == Guid.Empty) throw new ArgumentException("Specify a track.", nameof(request));
        ClientCacheStrategy = ClientCacheStrategy.Enabled;
        CoalesceCacheMisses = true;
        MaximumClientCacheDuration = TimeSpan.FromSeconds(8);
        RequireServerCacheDeadline = true;
        CacheDependencies = ClientCacheDomain.MusicContent;
        RequestQueryString = $"?MusicPublicId={request.MusicPublicId:D}";
        RequestJsonTypeInfo = MusicPlaybackJsonContext.Default.BaseApiRequestMusicInsightRequest;
        ResponseJsonTypeInfo = MusicPlaybackJsonContext.Default.BaseApiResponseMusicVoiceVariantsResponse;
    }
}
