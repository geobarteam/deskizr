namespace Deskizr.Contracts.Users;

/// <summary>The API's own query (roadmap item P-008): the users of one role, by their display names.</summary>
public sealed record GetUsersInRole(string RoleName);
