namespace Mizon.API.Client.Operations.Musics;

public sealed class MusicFileWaveformOperation : MizonApiRequest<MusicFileWaveformRequest, MusicFileWaveformResponse>
{
    public MusicFileWaveformOperation(MusicFileWaveformRequest request) : base(HttpMethod.GET, Endpoints.Musics.MusicFileWaveform, request)
    {
        ClientCacheStrategy = ClientCacheStrategy.Enabled;
        MaximumClientCacheDuration = TimeSpan.FromMinutes(15);
        CacheDependencies = ClientCacheDomain.MusicContent;
        RequestQueryString = $"?MusicFilePublicId={request.MusicFilePublicId:D}";
        RequestJsonTypeInfo = MusicPlaybackJsonContext.Default.BaseApiRequestMusicFileWaveformRequest;
        ResponseJsonTypeInfo = MusicPlaybackJsonContext.Default.BaseApiResponseMusicFileWaveformResponse;
    }
}