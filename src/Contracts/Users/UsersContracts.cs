namespace Deskizr.Contracts.Users;

/// <summary>
/// The users and roles a start of the API seeds (roadmap item P-003): the four TicketDesk roles always, and in demo mode the demo
/// users (the original's <c>TicketDesk.Web.Identity/Migrations/Configuration.cs:40-65</c> and
/// <c>TicketDesk.Web.Identity/Migrations/DemoIdentityDataManager.cs:52-101</c>). With <paramref name="CurrentUserId"/>, the signed-in
/// administrator of "Create Demo Data" (roadmap item P-025), the demo administrator is never added, as the original's
/// <c>SetupDemoIdentityData</c> adds it only without a current user.
/// </summary>
public sealed record SeedUsers(bool DemoMode, string? CurrentUserId = null);

/// <summary>
/// "Remove Demo Data" for the users (roadmap item P-025; the original's <c>DemoIdentityDataManager.RemoveIdentity</c>): every user but the
/// signed-in administrator removed, the roles made again, and that administrator put back in TdAdministrators.
/// </summary>
public sealed record RemoveUsers(string CurrentUserId);

/// <summary>
/// "Create Demo Data" for the notification settings (roadmap item P-025; the original's
/// <c>DemoPushNotificationDataManager.SetupDemoPushNotificationData</c>): each demo user's setting with its e-mail destination, when none is.
/// </summary>
public sealed record SetUpDemoNotificationSettings;

/// <summary>What the original's restart forgot that the port keeps in memory (roadmap item P-025, DEV-21): the user display names.</summary>
public sealed record ResetCaches;

/// <summary>
/// The API's own query (roadmap item P-008): every user's id, e-mail address and display name, as the original's
/// <c>UserDisplayInfoCache</c> keeps them (<c>TicketDesk.Web.Identity/Model/UserDisplayInfoCache.cs</c>).
/// </summary>
public sealed record GetUserDisplayInfo;

/// <summary>A user as other users see them named.</summary>
public sealed record UserDisplayInfoDto(string Id, string? Email, string DisplayName);

/// <summary>The API's own query (roadmap item P-008): the users of one role, by their display names.</summary>
public sealed record GetUsersInRole(string RoleName);

/// <summary>The API's own query (roadmap item P-019): every role, as the default new user roles offer them.</summary>
public sealed record GetRoles;
