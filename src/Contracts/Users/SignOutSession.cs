namespace Deskizr.Contracts.Users;

/// <summary>The API's own command: the session of this token is signed out (revoked).</summary>
public sealed record SignOutSession(string Token);
