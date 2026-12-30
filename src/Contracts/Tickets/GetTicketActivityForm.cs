namespace Deskizr.Contracts.Tickets;

/// <summary>
/// The API's own query (roadmap item P-012): the form of one activity on a ticket (the original's <c>/ticket-activity/load-activity</c>).
/// </summary>
public sealed record GetTicketActivityForm(int TicketId, string Activity, bool IsHelpDeskUser = false, bool DemoMode = false);
