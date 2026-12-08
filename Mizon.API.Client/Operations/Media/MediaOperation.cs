namespace Mizon.API.Client.Operations.Media;

public sealed class MediaOperation : MizonApiRequest<Requests.Media.MediaRequest, Responses.Media.MediaResponse>
{
    public MediaOperation(Requests.Media.MediaRequest request) : base(HttpMethod.GET, Endpoints.Medias.Media, request)
    {
        ClientCacheStrategy = ClientCacheStrategy.Enabled;
        CoalesceCacheMisses = true;
        MaximumClientCacheDuration = TimeSpan.FromMinutes(1);
        RequireServerCacheDeadline = true;
        CacheDependencies = ClientCacheDomain.MusicContent;
        RequestQueryString = $"?MediaPublicId={request.MediaPublicId:D}";
        RequestJsonTypeInfo = MusicLibraryJsonContext.Default.BaseApiRequestMediaRequest;
        ResponseJsonTypeInfo = MusicLibraryJsonContext.Default.BaseApiResponseMediaResponse;
    }
}
