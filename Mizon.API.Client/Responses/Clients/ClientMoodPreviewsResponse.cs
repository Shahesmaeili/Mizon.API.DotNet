namespace Mizon.API.Client.Responses.Clients;

public sealed class ClientMoodPreviewsResponse : IApiResponse
{
    public Dictionary<Guid, byte[]> Images { get; set; } = [];
}
