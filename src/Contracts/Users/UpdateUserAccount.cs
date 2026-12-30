namespace Deskizr.Contracts.Users;

/// <summary>The API's own command (roadmap item P-020): a user's account saved by the signed-in administrator.</summary>
public sealed record UpdateUserAccount(UserAccountForm Account, string CurrentUserId, bool DemoMode);
