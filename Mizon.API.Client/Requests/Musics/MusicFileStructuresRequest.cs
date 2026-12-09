namespace Mizon.API.Client.Requests.Musics;

public sealed class MusicFileStructuresRequest : IApiRequest
{
    public Guid MusicFilePublicId { get; init; }
}
