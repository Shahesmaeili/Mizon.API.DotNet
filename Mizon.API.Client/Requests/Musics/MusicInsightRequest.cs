namespace Mizon.API.Client.Requests.Musics;

public sealed class MusicInsightRequest : IApiRequest
{
    public Guid MusicPublicId { get; set; }
}
