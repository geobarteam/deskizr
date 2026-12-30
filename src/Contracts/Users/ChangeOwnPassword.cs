namespace Deskizr.Contracts.Users;

/// <summary>The API's own command: the signed-in user's password changed, their current session kept (<c>AccountController.cs:53-81</c>).</summary>
public sealed record ChangeOwnPassword(string UserId, string SessionToken, string OldPassword, string NewPassword, bool DemoMode);
