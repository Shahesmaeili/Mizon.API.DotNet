namespace Mizon.API.Client.Requests.Musics;

public sealed class MusicSuggestionRequest : IApiRequest
{
    public Guid? ExcludeMusicPublicId { get; set; }
}
