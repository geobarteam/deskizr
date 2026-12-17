namespace Deskizr.Contracts.Users;

/// <summary>The signed-in user, as the layout shows them and the pages' role lists read them.</summary>
public sealed record CurrentUserDto(string UserName, string DisplayName, IReadOnlyList<string> Roles);
