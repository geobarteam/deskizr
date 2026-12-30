namespace Deskizr.Application.Tickets.Domain;

/// <summary>
/// The first-run setup's settings (roadmap item P-024), the API's: <c>TicketDesk:SetupEnabled</c> (the original's
/// <c>ticketdesk:SetupEnabled</c>, on in its committed Web.config), and the demo settings the seed after create-database reads, as the
/// original's migrations' seed reads them.
/// </summary>
public sealed record SetupSetting(bool Enabled, bool DemoMode, bool ResetDemoData);
