namespace Deskizr.Contracts.Users;

/// <summary>The API's own command (roadmap item P-020): a user deleted by the signed-in administrator.</summary>
public sealed record DeleteUser(string Id, string CurrentUserId);
