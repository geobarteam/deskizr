namespace Deskizr.Contracts.Users;

/// <summary>What the edit-profile page shows (<c>AccountController.cs:84-89</c>).</summary>
public sealed record ProfileDto(string UserName, string? Email, string DisplayName);
