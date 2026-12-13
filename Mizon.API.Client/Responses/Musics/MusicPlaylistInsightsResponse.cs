namespace Mizon.API.Client.Responses.Musics;

public sealed record MusicPlaylistInsightsResponse(int Total, MusicPlaylistInsightItem? Latest) : IApiResponse
{
    public MusicPlaylistInsightItem[] Recent { get; init; } = [];
}

public sealed record MusicPlaylistInsightItem(Guid PublicId, string Title, DateTimeOffset AddedAt);
