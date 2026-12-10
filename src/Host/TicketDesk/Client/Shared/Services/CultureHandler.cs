using System.Globalization;
using System.Net.Http.Headers;

namespace Deskizr.Host.TicketDesk.Client.Shared.Services;

/// <summary>
/// Every request to the API carries the client's culture in <c>Accept-Language</c>, so the API answers in the language the
/// visitor chose, as every request of the original runs in the <c>_culture</c> cookie's culture (DEV-4, roadmap item P-002).
/// </summary>
public sealed class CultureHandler : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        request.Headers.AcceptLanguage.Clear();
        request.Headers.AcceptLanguage.Add(new StringWithQualityHeaderValue(CultureInfo.CurrentUICulture.Name));
        return base.SendAsync(request, cancellationToken);
    }
}
