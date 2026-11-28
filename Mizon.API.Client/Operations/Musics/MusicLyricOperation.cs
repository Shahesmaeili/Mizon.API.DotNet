namespace Mizon.API.Client.Operations.Musics;

public sealed class MusicLyricOperation : MizonApiRequest<MusicLyricRequest, MusicLyricResponse>
{
    public MusicLyricOperation(MusicLyricRequest request) : base(HttpMethod.GET, Endpoints.Musics.MusicLyric, request)
    {
        ClientCacheStrategy = ClientCacheStrategy.Enabled;
        MaximumClientCacheDuration = TimeSpan.FromMinutes(10);
        CacheDependencies = ClientCacheDomain.MusicContent;
        RequestQueryString = $"?MusicPublicId={request.MusicPublicId:D}";
        RequestJsonTypeInfo = MusicLyricsJsonContext.Default.BaseApiRequestMusicLyricRequest;
        ResponseJsonTypeInfo = MusicLyricsJsonContext.Default.BaseApiResponseMusicLyricResponse;
    }
}