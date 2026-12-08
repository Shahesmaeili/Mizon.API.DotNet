namespace Mizon.API.Client.Operations.Musics;

public sealed class MusicStemMixOperation : MizonApiRequest<MusicStemMixRequest, MusicStemMixResponse>
{
    public MusicStemMixOperation(MusicStemMixRequest request)
        : base(HttpMethod.GET, Endpoints.Musics.MusicStemMix, request)
    {
        ClientCacheStrategy = ClientCacheStrategy.Enabled;
        CoalesceCacheMisses = true;
        MaximumClientCacheDuration = TimeSpan.FromMinutes(2);
        RequireServerCacheDeadline = true;
        CacheDependencies = ClientCacheDomain.MusicContent;
        RequestQueryString = $"?MusicPublicId={request.MusicPublicId:D}";
        RequestJsonTypeInfo = MusicPlaybackJsonContext.Default.BaseApiRequestMusicStemMixRequest;
        ResponseJsonTypeInfo = MusicPlaybackJsonContext.Default.BaseApiResponseMusicStemMixResponse;
    }
}
