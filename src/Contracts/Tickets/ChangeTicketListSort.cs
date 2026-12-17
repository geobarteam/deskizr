namespace Deskizr.Contracts.Tickets;

/// <summary>The API's own command: a header's click for the signed-in user.</summary>
public sealed record ChangeTicketListSort(string UserId, bool IsHelpDeskUser, SortTicketList Sort);
