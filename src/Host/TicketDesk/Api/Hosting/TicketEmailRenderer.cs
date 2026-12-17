using Deskizr.Application.Tickets.Domain;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Deskizr.Host.TicketDesk.Api.Hosting;

/// <summary>
/// The ticket e-mail rendered by the API (roadmap item P-022, DEV-16, in place of Postal): the HTML body by the platform's
/// <see cref="HtmlRenderer"/> from <see cref="TicketEmailHtml"/>, the original's <c>Views/Emails/Ticket.Html.cshtml</c>; the text body as the
/// original's <c>Views/Emails/Ticket.Text.cshtml</c> writes it, a plain text that needs no HTML encoding.
/// </summary>
public sealed class TicketEmailRenderer(IServiceProvider services, ILoggerFactory loggers) : ITicketEmailRenderer
{
    public async Task<RenderedTicketEmail> RenderAsync(TicketEmail email, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(email);
        await using var renderer = new HtmlRenderer(services, loggers);
        var html = await renderer.Dispatcher.InvokeAsync(async () =>
            (await renderer.RenderComponentAsync<TicketEmailHtml>(ParameterView.FromDictionary(new Dictionary<string, object?> { [nameof(TicketEmailHtml.Email)] = email })))
                .ToHtmlString());
        return new RenderedTicketEmail(html, TicketEmailText.Text(email));
    }
}
