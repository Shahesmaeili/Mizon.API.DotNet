namespace Mizon.API.Client.Operations.Clients;

public sealed class FollowingActivitiesOperation : MizonApiRequest<FollowingActivitiesRequest, FollowingActivitiesResponse>
{
    public FollowingActivitiesOperation(FollowingActivitiesRequest request)
        : base(HttpMethod.POST, Endpoints.Clients.FollowingActivities, request)
    {
        ClientCacheStrategy = ClientCacheStrategy.Enabled;
        MaximumClientCacheDuration = TimeSpan.FromSeconds(3);
        IsReadOnlyPost = true;
        CompressionMethod = CompressionMethod.None;
        RequireServerCacheDeadline = true;
        CacheDependencies = ClientCacheDomain.Following | ClientCacheDomain.MusicContent | ClientCacheDomain.Profiles | ClientCacheDomain.Relationships;
        RequestJsonTypeInfo = FollowingActivitiesJsonContext.Default.BaseApiRequestFollowingActivitiesRequest;
        ResponseJsonTypeInfo = FollowingActivitiesJsonContext.Default.BaseApiResponseFollowingActivitiesResponse;
    }
}
