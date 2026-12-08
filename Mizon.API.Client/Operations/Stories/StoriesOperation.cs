using Mizon.API.Client.Requests.Stories;
using Mizon.API.Client.Responses.Stories;
namespace Mizon.API.Client.Operations.Stories;
public sealed class StoriesOperation : MizonApiRequest<StoriesRequest, StoriesResponse>
{
    public StoriesOperation() : base(HttpMethod.GET, Endpoints.Stories.List, new())
    {
        ClientCacheStrategy = ClientCacheStrategy.Enabled;
        MaximumClientCacheDuration = TimeSpan.FromSeconds(15);
        RequireServerCacheDeadline = true;
        CacheDependencies = ClientCacheDomain.Stories | ClientCacheDomain.Profiles | ClientCacheDomain.Relationships;
        RequestQueryString = string.Empty;
        RequestJsonTypeInfo = StoryPlaybackJsonContext.Default.BaseApiRequestStoriesRequest;
        ResponseJsonTypeInfo = StoryPlaybackJsonContext.Default.BaseApiResponseStoriesResponse;
    }
}
