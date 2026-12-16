using System.Text.Json.Serialization;

namespace Mizon.API.Client.Serialization;

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, PropertyNameCaseInsensitive = true)]
[JsonSerializable(typeof(BaseApiRequest<MusicFileWaveformRequest>))]
[JsonSerializable(typeof(BaseApiRequest<MusicFileStructuresRequest>))]
[JsonSerializable(typeof(BaseApiRequest<MusicSuggestionRequest>))]
[JsonSerializable(typeof(BaseApiResponse<MusicSuggestionResponse>))]
[JsonSerializable(typeof(BaseApiResponse<MusicFileWaveformResponse>))]
[JsonSerializable(typeof(BaseApiResponse<MusicFileStructuresResponse>))]
[JsonSerializable(typeof(BaseApiRequest<MusicStemMixRequest>))]
[JsonSerializable(typeof(BaseApiResponse<MusicStemMixResponse>))]
[JsonSerializable(typeof(BaseApiRequest<MusicViewTrendRequest>))]
[JsonSerializable(typeof(BaseApiResponse<MusicViewTrendResponse>))]
[JsonSerializable(typeof(BaseApiRequest<MusicInsightRequest>))]
[JsonSerializable(typeof(BaseApiResponse<MusicViewHistoryResponse>))]
[JsonSerializable(typeof(BaseApiResponse<MusicCommentInsightsResponse>))]
[JsonSerializable(typeof(BaseApiResponse<MusicListeningInsightsResponse>))]
[JsonSerializable(typeof(BaseApiResponse<MusicPlaylistInsightsResponse>))]
[JsonSerializable(typeof(BaseApiResponse<MusicVoiceVariantsResponse>))]
[JsonSerializable(typeof(BaseApiResponse<MusicPulseInsightsResponse>))]
internal partial class MusicPlaybackJsonContext : JsonSerializerContext;
