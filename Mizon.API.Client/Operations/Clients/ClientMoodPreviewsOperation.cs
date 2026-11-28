namespace Mizon.API.Client.Operations.Clients;

public sealed class ClientMoodPreviewsOperation : MizonApiRequest<ClientMoodPreviewsRequest, ClientMoodPreviewsResponse>
{
    public const int MaximumImages = 32;

    public ClientMoodPreviewsOperation(ClientMoodPreviewsRequest request) : base(HttpMethod.GET, Endpoints.Clients.ClientMoodPreviews, request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.MediaPublicIds.Count is 0 or > MaximumImages || request.MediaPublicIds.Contains(Guid.Empty))
            throw new ArgumentException("Supply up to 32 non-empty preview IDs.", nameof(request));

        var ids = request.MediaPublicIds.Distinct().Order().Select(static id => id.ToString("D"));
        RequestQueryString = "?MediaPublicIds=" + string.Join(",", ids);
        MaximumClientCacheDuration = TimeSpan.FromMinutes(30);
        ClientCacheStrategy = ClientCacheStrategy.Enabled;
        RequestJsonTypeInfo = ClientMoodJsonContext.Default.BaseApiRequestClientMoodPreviewsRequest;
        ResponseJsonTypeInfo = ClientMoodJsonContext.Default.BaseApiResponseClientMoodPreviewsResponse;
    }
}
