namespace Mizon.API.Client.Operations.Clients;

public sealed class ClientProfileOperation : MizonApiRequest<ClientProfileRequest, ClientProfileResponse>
{
    public ClientProfileOperation(ClientProfileRequest request)
        : base(HttpMethod.GET, Endpoints.Clients.ClientProfile, request)
    {
        ClientCacheStrategy = ClientCacheStrategy.Enabled;
        MaximumClientCacheDuration = TimeSpan.FromSeconds(8);
        CacheDependencies = ClientCacheDomain.Profiles | ClientCacheDomain.Relationships;
        RequestQueryString = $"?ClientPublicId={request.ClientPublicId:D}";
        RequestJsonTypeInfo = SearchJsonContext.Default.BaseApiRequestClientProfileRequest;
        ResponseJsonTypeInfo = SearchJsonContext.Default.BaseApiResponseClientProfileResponse;
    }
}
