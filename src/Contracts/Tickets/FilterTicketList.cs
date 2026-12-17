namespace Deskizr.Contracts.Tickets;

/// <summary>
/// The filter bar's post (the original's <c>/tickets/filterList</c>): the page size and the status, owner and assigned filters of a list,
/// each value as the original's select lists name it (<c>Any</c>, <c>Open</c> or a status; <c>anyone</c> or a user id; <c>anyone</c>,
/// <c>unassigned</c> or a user id). An empty value leaves its filter as it is.
/// </summary>
public sealed record FilterTicketList(string ListName, int PageSize, string? TicketStatus, string? Owner, string? AssignedTo);
