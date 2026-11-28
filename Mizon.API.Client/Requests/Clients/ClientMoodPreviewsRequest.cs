namespace Mizon.API.Client.Requests.Clients;

public sealed class ClientMoodPreviewsRequest : IApiRequest
{
    public IReadOnlyList<Guid> MediaPublicIds { get; init; } = [];
}
