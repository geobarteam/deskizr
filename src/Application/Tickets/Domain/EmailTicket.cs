namespace Deskizr.Application.Tickets.Domain;

/// <summary>The ticket as the e-mail shows it: its users by their display names (null for none), its details as sanitized HTML, its events newest first.</summary>
public sealed record EmailTicket(
    int TicketId,
    string Title,
    string StatusName,
    string? ProjectName,
    IReadOnlyList<string> Tags,
    string? Priority,
    string Category,
    string TicketType,
    string? AssignedToName,
    string? OwnerName,
    string? LastUpdateByName,
    DateTimeOffset LastUpdateDate,
    string DetailsHtml,
    IReadOnlyList<EmailTicketEvent> Events);
