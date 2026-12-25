namespace Deskizr.Contracts.Users;

/// <summary>A user on the user list (<c>Views/UserAdministration/_UserList.cshtml</c>): their names, their roles' display names, and whether a lock holds.</summary>
public sealed record UserListItemDto(string Id, string UserName, string DisplayName, string[] Roles, bool IsLocked);
