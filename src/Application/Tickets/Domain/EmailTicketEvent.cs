namespace Deskizr.Application.Tickets.Domain;

/// <summary>An event of the ticket as the e-mail shows it, its comment as sanitized HTML or null.</summary>
public sealed record EmailTicketEvent(string? EventByName, string? EventDescription, DateTimeOffset EventDate, string? CommentHtml);
