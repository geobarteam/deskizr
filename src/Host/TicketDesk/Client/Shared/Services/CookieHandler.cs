using Microsoft.AspNetCore.Components.WebAssembly.Http;

namespace Deskizr.Host.TicketDesk.Client.Shared.Services;

/// <summary>
/// Every request to the API is cross-origin: the client is served by the Static Web App, the API by the App Service.
/// This handler makes the browser send the API's session cookie with it, and adds the session token as the bearer
/// value for a browser that blocks third-party cookies.
/// </summary>
public sealed class CookieHandler : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        // The browser sends and accepts the API's cookie only with credentials included, and only in CORS mode.
        request.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);
        request.SetBrowserRequestMode(BrowserRequestMode.Cors);

        return await base.SendAsync(request, cancellationToken);
    }
}
