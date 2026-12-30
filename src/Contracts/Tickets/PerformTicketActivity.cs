namespace Deskizr.Contracts.Tickets;

/// <summary>The API's own command: the signed-in ticket user performs an activity on a ticket; Edit Attachments does nothing in demo mode (P-015).</summary>
public sealed record PerformTicketActivity(
    string UserId, bool IsAdministrator, bool IsHelpDeskUser, int TicketId, string Activity, TicketActivityValues Values, bool DemoMode = false);
