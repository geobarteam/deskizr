namespace Deskizr.Contracts.Users;

/// <summary>
/// The users and roles a start of the API seeds (roadmap item P-003): the four TicketDesk roles always, and in demo mode the demo
/// users (the original's <c>TicketDesk.Web.Identity/Migrations/Configuration.cs:40-65</c> and
/// <c>TicketDesk.Web.Identity/Migrations/DemoIdentityDataManager.cs:52-101</c>). With <paramref name="CurrentUserId"/>, the signed-in
/// administrator of "Create Demo Data" (roadmap item P-025), the demo administrator is never added, as the original's
/// <c>SetupDemoIdentityData</c> adds it only without a current user.
/// </summary>
public sealed record SeedUsers(bool DemoMode, string? CurrentUserId = null);
