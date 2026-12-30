namespace Deskizr.Contracts.Tickets;

/// <summary>The API's own command: the filter bar's post for the signed-in user.</summary>
public sealed record ChangeTicketListFilter(string UserId, bool IsHelpDeskUser, FilterTicketList Filter);
