namespace Deskizr.Contracts.Users;

/// <summary>
/// The users and roles a start of the API seeds (roadmap item P-003): the four TicketDesk roles always, and in demo mode the demo
/// users (the original's <c>TicketDesk.Web.Identity/Migrations/Configuration.cs:40-65</c> and
/// <c>TicketDesk.Web.Identity/Migrations/DemoIdentityDataManager.cs:52-101</c>).
/// </summary>
public sealed record SeedUsers(bool DemoMode);
