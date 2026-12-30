namespace Deskizr.Contracts.Users;

/// <summary>The API's own command (roadmap item P-020): a user created by an administrator.</summary>
public sealed record CreateUser(string UserName, string Email, string Password, string DisplayName);
