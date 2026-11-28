namespace Mizon.API.Client.Operations.Musics;

public sealed class MusicCommentTagSearchOperation : MizonApiRequest<MusicCommentTagSearchRequest, MusicCommentTagSearchResponse>
{
    public MusicCommentTagSearchOperation(MusicCommentTagSearchRequest request) : base(HttpMethod.GET, Endpoints.Musics.MusicCommentTagSearch, request)
    {
        ClientCacheStrategy = ClientCacheStrategy.Enabled;
        MaximumClientCacheDuration = TimeSpan.FromSeconds(10);
        CacheDependencies = ClientCacheDomain.Profiles | ClientCacheDomain.MusicContent | ClientCacheDomain.Relationships;
        RequestJsonTypeInfo = MusicCommentsJsonContext.Default.BaseApiRequestMusicCommentTagSearchRequest;
        ResponseJsonTypeInfo = MusicCommentsJsonContext.Default.BaseApiResponseMusicCommentTagSearchResponse;
        RequestQueryString = $"?Type={Uri.EscapeDataString(request.Type)}&Query={Uri.EscapeDataString(request.Query)}";
    }
}
