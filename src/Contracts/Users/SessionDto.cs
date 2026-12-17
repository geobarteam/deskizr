namespace Deskizr.Contracts.Users;

/// <summary>A sign-in that succeeded:the session token for a browser that blocks the API's cookie, and when it expires.</summary>
public sealed record SessionDto(string Token, DateTimeOffset Expires, bool Persistent);
