namespace Deskizr.Contracts.Tickets;

/// <summary>
/// The API's own query (roadmap item P-008): one page of one of the signed-in user's ticket lists. No list name: the first list of the
/// user's role, as the original's <c>TicketCenterController.Index</c> chooses it.
/// </summary>
public sealed record GetTicketList(string UserId, bool IsHelpDeskUser, string? ListName, int Page);
