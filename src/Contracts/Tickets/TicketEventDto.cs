namespace Deskizr.Contracts.Tickets;

/// <summary>An event of a ticket's history: who, what, when, and its comment as sanitized HTML, null when it has none.</summary>
public sealed record TicketEventDto(string? EventByName, string? EventDescription, DateTimeOffset EventDate, string? CommentHtml);
