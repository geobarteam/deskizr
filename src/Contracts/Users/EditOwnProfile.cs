namespace Deskizr.Contracts.Users;

/// <summary>The API's own command: the signed-in user's e-mail address and display name changed (<c>AccountController.cs:93-126</c>).</summary>
public sealed record EditOwnProfile(string UserId, string Email, string DisplayName, bool DemoMode);
