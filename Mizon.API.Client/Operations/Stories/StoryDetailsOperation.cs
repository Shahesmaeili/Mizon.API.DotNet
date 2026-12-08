using Mizon.API.Client.Requests.Stories;
using Mizon.API.Client.Responses.Stories;

namespace Mizon.API.Client.Operations.Stories;

public sealed class StoryDetailsOperation : MizonApiRequest<StoryRequest, StoryResponse>
{
    public StoryDetailsOperation(StoryRequest request) : base(HttpMethod.GET, Endpoints.Stories.StoryDetails, request)
    {
        ClientCacheStrategy = ClientCacheStrategy.Enabled;
        MaximumClientCacheDuration = TimeSpan.FromSeconds(8);
        RequireServerCacheDeadline = true;
        CacheDependencies = ClientCacheDomain.Stories | ClientCacheDomain.StoryEngagement | ClientCacheDomain.Profiles | ClientCacheDomain.Relationships | ClientCacheDomain.MusicContent;
        RequestJsonTypeInfo = StoryPlaybackJsonContext.Default.BaseApiRequestStoryRequest;
        RequestQueryString = $"?StoryPublicId={request.StoryPublicId:D}";
        ResponseJsonTypeInfo = StoryPlaybackJsonContext.Default.BaseApiResponseStoryResponse;
    }
}
