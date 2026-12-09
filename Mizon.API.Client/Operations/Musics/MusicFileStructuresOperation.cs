namespace Mizon.API.Client.Operations.Musics;

public sealed class MusicFileStructuresOperation : MizonApiRequest<MusicFileStructuresRequest, MusicFileStructuresResponse>
{
    public MusicFileStructuresOperation(MusicFileStructuresRequest request)
        : base(HttpMethod.GET, Endpoints.Musics.MusicFileStructures, request)
    {
        if (request.MusicFilePublicId == Guid.Empty)
            throw new ArgumentException("Specify a music file.", nameof(request));

        ClientCacheStrategy = ClientCacheStrategy.Enabled;
        MaximumClientCacheDuration = TimeSpan.FromMinutes(2);
        RequireServerCacheDeadline = true;
        CacheDependencies = ClientCacheDomain.MusicContent;
        RequestQueryString = $"?MusicFilePublicId={request.MusicFilePublicId:D}";
        RequestJsonTypeInfo = MusicPlaybackJsonContext.Default.BaseApiRequestMusicFileStructuresRequest;
        ResponseJsonTypeInfo = MusicPlaybackJsonContext.Default.BaseApiResponseMusicFileStructuresResponse;
    }
}
