namespace Mizon.API.Client.Operations.Musics;

public sealed class MusicGenreTypesOperation : MizonApiRequest<MusicGenreTypesRequest, MusicGenreTypesResponse>
{
    public MusicGenreTypesOperation(MusicGenreTypesRequest request) : base(HttpMethod.GET, Endpoints.Musics.MusicGenreTypes, request)
    {
        ClientCacheStrategy = ClientCacheStrategy.Enabled;
        MaximumClientCacheDuration = TimeSpan.FromMinutes(3);
        CacheDependencies = ClientCacheDomain.MusicContent;
        RequestQueryString = string.Empty;
        RequestJsonTypeInfo = MusicCatalogJsonContext.Default.BaseApiRequestMusicGenreTypesRequest;
        ResponseJsonTypeInfo = MusicCatalogJsonContext.Default.BaseApiResponseMusicGenreTypesResponse;
    }
}
