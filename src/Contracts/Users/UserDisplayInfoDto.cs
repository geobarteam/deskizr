namespace Deskizr.Contracts.Users;

/// <summary>A user as other users see them named.</summary>
public sealed record UserDisplayInfoDto(string Id, string? Email, string DisplayName);
