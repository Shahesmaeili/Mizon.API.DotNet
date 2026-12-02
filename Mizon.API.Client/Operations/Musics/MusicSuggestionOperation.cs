namespace Mizon.API.Client.Operations.Musics;

public sealed class MusicSuggestionOperation : MizonApiRequest<MusicSuggestionRequest, MusicSuggestionResponse>
{
    public MusicSuggestionOperation(MusicSuggestionRequest request) : base(HttpMethod.GET, Endpoints.Musics.MusicSuggestion, request)
    {
        ClientCacheStrategy = ClientCacheStrategy.Disabled;
        if (request.ExcludeMusicPublicId is Guid id)
            RequestQueryString = $"?ExcludeMusicPublicId={id:D}";
        RequestJsonTypeInfo = MusicPlaybackJsonContext.Default.BaseApiRequestMusicSuggestionRequest;
        ResponseJsonTypeInfo = MusicPlaybackJsonContext.Default.BaseApiResponseMusicSuggestionResponse;
    }
}
