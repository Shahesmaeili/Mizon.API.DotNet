namespace Mizon.API.Client.Operations.Musics;

public sealed class MusicFileOperation : MizonApiRequest<MusicFileRequest, MusicFileResponse>
{
    public MusicFileOperation(MusicFileRequest request) : base(HttpMethod.GET, Endpoints.Musics.MusicFile, request)
    {
        ClientCacheStrategy = ClientCacheStrategy.Enabled;
        CoalesceCacheMisses = true;
        MaximumClientCacheDuration = TimeSpan.FromMinutes(1);
        RequireServerCacheDeadline = true;
        CacheDependencies = ClientCacheDomain.MusicContent;
        RequestQueryString = $"?MusicPublicId={request.MusicPublicId:D}";
        RequestJsonTypeInfo = SearchJsonContext.Default.BaseApiRequestMusicFileRequest;
        ResponseJsonTypeInfo = SearchJsonContext.Default.BaseApiResponseMusicFileResponse;
    }
}
