namespace Deskizr.Contracts.Tickets;

/// <summary>
/// A ticket found (<c>Views/Search/Index.cshtml</c>): its number, title and status, its project, tags, priority, category and type, its
/// users by display name, its last update, and its details as text without markup, cut after 100 characters.
/// </summary>
public sealed record SearchResultDto(
    int TicketId,
    string Title,
    string TicketStatusName,
    string? ProjectName,
    string[] Tags,
    string? Priority,
    string? Category,
    string? TicketType,
    string? AssignedToName,
    string? OwnerName,
    string? LastUpdateByName,
    DateTimeOffset LastUpdateDate,
    string DetailsText);
