namespace Mizon.API.Client.Operations.Musics;

public sealed class MusicFeaturesOperation : MizonApiRequest<MusicFeaturesRequest, MusicFeaturesResponse>
{
    public MusicFeaturesOperation(MusicFeaturesRequest request) : base(HttpMethod.POST, Endpoints.Musics.MusicFeatures, request)
    {
        ClientCacheStrategy = ClientCacheStrategy.Enabled;
        MaximumClientCacheDuration = TimeSpan.FromSeconds(5);
        IsReadOnlyPost = true;
        CompressionMethod = CompressionMethod.None;
        RequireServerCacheDeadline = true;
        CacheDependencies = ClientCacheDomain.MusicContent | ClientCacheDomain.MusicCounters | ClientCacheDomain.Profiles;
        RequestJsonTypeInfo = MusicFeaturesJsonContext.Default.BaseApiRequestMusicFeaturesRequest;
        ResponseJsonTypeInfo = MusicFeaturesJsonContext.Default.BaseApiResponseMusicFeaturesResponse;
    }
}
