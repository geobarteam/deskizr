namespace Deskizr.Contracts.Users;

/// <summary>A delete's outcome: back to the list, or the user's page again (the signed-in administrator's own account).</summary>
public sealed record UserDeletedDto(bool BackToList);
