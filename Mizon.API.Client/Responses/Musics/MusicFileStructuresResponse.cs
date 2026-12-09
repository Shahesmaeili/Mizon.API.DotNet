namespace Mizon.API.Client.Responses.Musics;

public sealed record MusicFileStructuresResponse(Guid MusicFilePublicId, MusicFileStructureResponse[] Segments) : IApiResponse;

public sealed record MusicFileStructureResponse(Guid TypePublicId, string Title, string? PersianTitle, string AccentColorHex,
    int StartTimeInMilliseconds, int EndTimeInMilliseconds);
