namespace Deskizr.Contracts.Tickets;

/// <summary>
/// The API's own query (roadmap item P-010): one ticket as the signed-in ticket user sees it on its page, with the activities the user may
/// use on it (the original's <c>TdDomainSecurityProviderBase.GetValidTicketActivities</c>), the administrators acting as the owner too.
/// </summary>
public sealed record GetTicket(string UserId, bool IsAdministrator, bool IsHelpDeskUser, int TicketId);
