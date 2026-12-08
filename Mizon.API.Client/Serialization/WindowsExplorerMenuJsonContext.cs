using System.Text.Json.Serialization;

namespace Mizon.API.Client.Serialization;

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, PropertyNameCaseInsensitive = true)]
[JsonSerializable(typeof(BaseApiRequest<WindowsExplorerMenuRequest>))]
[JsonSerializable(typeof(BaseApiResponse<WindowsExplorerMenuResponse>))]
internal partial class WindowsExplorerMenuJsonContext : JsonSerializerContext;
