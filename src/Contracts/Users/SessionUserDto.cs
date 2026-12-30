namespace Deskizr.Contracts.Users;

/// <summary>The user of a valid session, and the session's expiry after it slid.</summary>
public sealed record SessionUserDto(string UserId, string UserName, string DisplayName, IReadOnlyList<string> Roles, bool Persistent, DateTimeOffset Expires);
