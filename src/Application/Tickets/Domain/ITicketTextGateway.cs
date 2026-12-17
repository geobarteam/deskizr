namespace Deskizr.Application.Tickets.Domain;

/// <summary>
/// A ticket's text as the page shows it (roadmap item P-010, DEV-11): Markdown rendered to HTML, and every HTML sanitized
/// (<c>TicketExtensions.HtmlDetails</c>, <c>TicketEventExtensions.HtmlComment</c>).
/// </summary>
public interface ITicketTextGateway
{
    /// <summary>The text as sanitized HTML; Markdown when <paramref name="isHtml"/> is false.</summary>
    string ToSafeHtml(string? text, bool isHtml);
}
