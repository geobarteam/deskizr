namespace Deskizr.Application.Tickets.Domain;

/// <summary>
/// The renderer of the ticket e-mail (DEV-16: the platform's <c>HtmlRenderer</c> in place of Postal), implemented by the API as the mail
/// sender is (BR-7), since it needs the web framework, as the original's views <c>Views/Emails/Ticket.Html.cshtml</c> and
/// <c>Ticket.Text.cshtml</c> write it.
/// </summary>
public interface ITicketEmailRenderer
{
    Task<RenderedTicketEmail> RenderAsync(TicketEmail email, CancellationToken cancellationToken);
}
