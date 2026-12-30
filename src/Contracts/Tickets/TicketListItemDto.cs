namespace Deskizr.Contracts.Tickets;

/// <summary>
/// A row of a list: the owner and the assigned user by their display names (empty for an unknown or no user), the status by its name
/// (<c>Active</c>, <c>MoreInfo</c>, <c>Resolved</c>, <c>Closed</c>), the dates as stored, and whether the ticket is due today or overdue.
/// </summary>
public sealed record TicketListItemDto(
    int TicketId,
    string Title,
    string? ProjectName,
    string TicketStatus,
    string? OwnerName,
    string? AssignedToName,
    string TicketType,
    string Category,
    string? Priority,
    DateTimeOffset? TargetDate,
    DateTimeOffset? DueDate,
    DateTimeOffset CreatedDate,
    DateTimeOffset LastUpdateDate,
    bool IsDue,
    bool IsOverDue);
