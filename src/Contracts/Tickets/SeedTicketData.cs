namespace Deskizr.Contracts.Tickets;

/// <summary>
/// The domain data a start of the API seeds (roadmap item P-003): on a new database the Default project and, in demo mode, the demo
/// data; with <paramref name="ResetDemoData"/> the demo data again on every start (the original's
/// <c>TicketDesk.Domain/Migrations/Configuration.cs:31-44</c> and <c>TicketDesk.Web.Client/App_Start/DatabaseConfig.cs:47-75, 121-129</c>).
/// </summary>
public sealed record SeedTicketData(bool DemoMode, bool ResetDemoData);
