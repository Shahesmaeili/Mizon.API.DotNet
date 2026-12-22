namespace Mizon.API.Client.Requests.Musics;

public sealed class MusicAlbumDetailsRequest : IApiRequest
{
    public Guid AlbumPublicId { get; set; }
    public int Page { get; set; }
}
