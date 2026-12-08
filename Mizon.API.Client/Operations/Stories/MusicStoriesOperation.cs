using Mizon.API.Client.Requests.Stories;
using Mizon.API.Client.Responses.Stories;

namespace Mizon.API.Client.Operations.Stories;

public sealed class MusicStoriesOperation : MizonApiRequest<MusicStoriesRequest, StoriesResponse>
{
    public MusicStoriesOperation(MusicStoriesRequest request) : base(HttpMethod.GET, Endpoints.Stories.MusicStories, request)
    {
        ClientCacheStrategy = ClientCacheStrategy.Enabled;
        MaximumClientCacheDuration = TimeSpan.FromSeconds(15);
        RequireServerCacheDeadline = true;
        CacheDependencies = ClientCacheDomain.Stories | ClientCacheDomain.Profiles | ClientCacheDomain.Relationships;
        RequestQueryString = $"?MusicPublicId={request.MusicPublicId:D}";
        RequestJsonTypeInfo = StoryPlaybackJsonContext.Default.BaseApiRequestMusicStoriesRequest;
        ResponseJsonTypeInfo = StoryPlaybackJsonContext.Default.BaseApiResponseStoriesResponse;
    }
}
