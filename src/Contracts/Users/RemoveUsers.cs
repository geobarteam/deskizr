namespace Deskizr.Contracts.Users;

/// <summary>
/// "Remove Demo Data" for the users (roadmap item P-025; the original's <c>DemoIdentityDataManager.RemoveIdentity</c>): every user but the
/// signed-in administrator removed, the roles made again, and that administrator put back in TdAdministrators.
/// </summary>
public sealed record RemoveUsers(string CurrentUserId);
