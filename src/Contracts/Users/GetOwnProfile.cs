namespace Deskizr.Contracts.Users;

/// <summary>The API's own query: the signed-in user's profile.</summary>
public sealed record GetOwnProfile(string UserId);
