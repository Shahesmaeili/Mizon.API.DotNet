namespace Mizon.API;

/// <summary>
/// Represents a request to the Mizon API.
/// </summary>
/// <typeparam name="TApiRequest">The type of the API request data. Must implement <see cref="IApiRequest"/>.</typeparam>
/// <typeparam name="TApiResponse">The type of the API response data. Must implement <see cref="IApiResponse"/>.</typeparam>
public class MizonApiRequest<TApiRequest, TApiResponse>
    where TApiRequest : IApiRequest
    where TApiResponse : IApiResponse
{

    /// <summary>
    /// The underlying base API request object.
    /// It is initialized with the provided request data.
    /// </summary>
    protected internal BaseApiRequest<TApiRequest> BaseApiRequest { get; init; } = new();

    // Operations can supply source-generated metadata and a typed GET query for
    // NativeAOT without forcing reflection on their request/response graph.
    protected internal System.Text.Json.Serialization.Metadata.JsonTypeInfo<BaseApiRequest<TApiRequest>>? RequestJsonTypeInfo { get; init; }
    protected internal System.Text.Json.Serialization.Metadata.JsonTypeInfo<BaseApiResponse<TApiResponse>>? ResponseJsonTypeInfo { get; init; }
    protected internal string? RequestQueryString { get; init; }


    /// <summary>
    /// Indicates whether the request requires authorization.
    /// Defaults to true.
    /// </summary>
    protected internal bool NeedAuthorized { get; init; } = true;

    protected internal Func<TApiResponse, string>? PropertyForToken { get; init; }

    /// <summary>
    /// The client-side cache policy. Declare it explicitly on audited reads.
    /// </summary>
    protected internal ClientCacheStrategy ClientCacheStrategy { get; init; }


    /// <summary>
    /// The maximum time that a cached response is considered valid.
    /// </summary>
    protected internal TimeSpan? MaximumClientCacheDuration { get; init; }

    // POST is cacheable only when the operation is explicitly read-only.
    protected internal bool IsReadOnlyPost { get; init; }
    protected internal bool RequireServerCacheDeadline { get; init; }
    protected internal bool CoalesceCacheMisses { get; init; }
    protected internal ClientCacheDomain CacheDependencies { get; init; }
    protected internal ClientCacheDomain InvalidatedCacheDomains { get; init; }
    protected internal object? Token { get; init; }

    /// <summary>
    /// The request timeout duration.
    /// Defaults to 10 seconds.
    /// </summary>
    protected internal TimeSpan CallTimeoutDuration { get; init; } = TimeSpan.FromSeconds(10);


    /// <summary>
    /// The compression method to use for the request body.
    /// Defaults to GZip.
    /// </summary>
    protected internal CompressionMethod CompressionMethod { get; init; } = CompressionMethod.GZip;


    /// <summary>
    /// The HTTP method to use for the request.
    /// </summary>
    protected internal HttpMethod HttpMethod { get; private set; }


    /// <summary>
    /// The API endpoint to target.
    /// </summary>
    protected internal string Endpoint { get; private set; }


    /// <summary>
    /// Represents a request to the Mizon API.
    /// </summary>
    /// <param name="httpMethod">The HTTP method to use for the request.</param>
    /// <param name="endpoint">The API endpoint to target.</param>
    /// <param name="apiRequest">The data to send with the request.</param>
    public MizonApiRequest(HttpMethod httpMethod, string endpoint, TApiRequest apiRequest)
    {
        BaseApiRequest.Content = apiRequest;
        HttpMethod = httpMethod;
        Endpoint = endpoint;
    }
}
