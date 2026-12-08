namespace Mizon.API.Client.Operations.Clients;

public sealed class WindowsExplorerMenuOperation : MizonApiRequest<WindowsExplorerMenuRequest, WindowsExplorerMenuResponse>
{
    public WindowsExplorerMenuOperation()
        : base(HttpMethod.GET, Endpoints.Clients.WindowsExplorerMenu, new())
    {
        RequestQueryString = string.Empty;
        ClientCacheStrategy = ClientCacheStrategy.Enabled;
        MaximumClientCacheDuration = TimeSpan.FromSeconds(45);
        RequireServerCacheDeadline = true;
        RequestJsonTypeInfo = WindowsExplorerMenuJsonContext.Default.BaseApiRequestWindowsExplorerMenuRequest;
        ResponseJsonTypeInfo = WindowsExplorerMenuJsonContext.Default.BaseApiResponseWindowsExplorerMenuResponse;
    }
}
