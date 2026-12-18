namespace Deskizr.Contracts.Tickets;

/// <summary>
/// The API's own query (roadmap item P-011): the new ticket form of the signed-in ticket user, in demo mode or not (the original's
/// <c>ticketdesk:DemoModeEnabled</c>).
/// </summary>
public sealed record GetNewTicketForm(string UserId, bool IsHelpDeskUser, bool DemoMode);
