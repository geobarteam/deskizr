namespace Deskizr.Contracts.Tickets;

/// <summary>
/// The filter bar's values as its select lists show them selected, and which of the three filters the list does not let the user change.
/// </summary>
public sealed record TicketListFilterDto(
    int PageSize,
    string TicketStatus,
    string Owner,
    string AssignedTo,
    bool TicketStatusDisabled,
    bool OwnerDisabled,
    bool AssignedToDisabled);
