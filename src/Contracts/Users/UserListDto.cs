namespace Deskizr.Contracts.Users;

/// <summary>One page of the user list, 25 users a page, by display name (<c>UserAdministrationController.cs:224-238</c>).</summary>
public sealed record UserListDto(UserListItemDto[] Users, int Page, int PageCount);
