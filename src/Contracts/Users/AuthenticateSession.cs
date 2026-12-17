namespace Deskizr.Contracts.Users;

/// <summary>The API's own command, on every request that carries a session token: who it is, and the session slid forward.</summary>
public sealed record AuthenticateSession(string Token);
