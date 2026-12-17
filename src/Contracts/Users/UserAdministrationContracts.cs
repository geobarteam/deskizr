using System.ComponentModel.DataAnnotations;
using Deskizr.Contracts.Localization;
using Deskizr.Contracts.Tickets;
using Refit;
using ModelStrings = Deskizr.Contracts.Localization.Models.Strings;

namespace Deskizr.Contracts.Users;

/// <summary>A user on the user list (<c>Views/UserAdministration/_UserList.cshtml</c>): their names, their roles' display names, and whether a lock holds.</summary>
public sealed record UserListItemDto(string Id, string UserName, string DisplayName, string[] Roles, bool IsLocked);

/// <summary>One page of the user list, 25 users a page, by display name (<c>UserAdministrationController.cs:224-238</c>).</summary>
public sealed record UserListDto(UserListItemDto[] Users, int Page, int PageCount);

/// <summary>
/// A user's account as the edit page shows and posts it (the original's <c>UserAccountInfoViewModel</c>,
/// <c>TicketDesk.Web.Client/Models/AccountViewModel.cs:63-114</c>): the user's names and e-mail address, the lock, the disabled account and
/// the roles, by name. The display name carries the rules of the original's <c>TicketDeskUser.DisplayName</c>; the user name and the
/// e-mail address are checked at the save, as ASP.NET Identity 2's user validator checks them.
/// </summary>
public sealed record UserAccountForm
{
    public string? Id { get; set; }

    public string? UserName { get; set; }

    public string? Email { get; set; }

    [Required(ErrorMessageResourceName = nameof(Validation.FieldRequired), ErrorMessageResourceType = typeof(Validation))]
    [StringLength(100, ErrorMessageResourceName = nameof(Validation.FieldMaximumLength), ErrorMessageResourceType = typeof(Validation))]
    [Display(Name = nameof(ModelStrings.DisplayName), ResourceType = typeof(ModelStrings))]
    public string? DisplayName { get; set; }

    public bool IsLocked { get; set; }

    public bool IsDisabled { get; set; }

    public string[] Roles { get; set; } = [];
}

/// <summary>
/// A user's edit page: the account, none for a user who does not exist (the original goes to the list); the end of a lock, in UTC, for
/// its "unlock at" hint; and every role the roles list offers, by name and display name.
/// </summary>
public sealed record UserEditDto(UserAccountForm? Account, DateTime? LockoutEndUtc, RoleOptionDto[] Roles);

/// <summary>A delete's outcome: back to the list, or the user's page again (the signed-in administrator's own account).</summary>
public sealed record UserDeletedDto(bool BackToList);

/// <summary>The API's own query (roadmap item P-020): one page of the user list.</summary>
public sealed record GetUserList(int Page);

/// <summary>The API's own query (roadmap item P-020): a user's edit page.</summary>
public sealed record GetUserEdit(string Id);

/// <summary>The API's own command (roadmap item P-020): a user's account saved by the signed-in administrator.</summary>
public sealed record UpdateUserAccount(UserAccountForm Account, string CurrentUserId, bool DemoMode);

/// <summary>The API's own command (roadmap item P-020): a user deleted by the signed-in administrator.</summary>
public sealed record DeleteUser(string Id, string CurrentUserId);

/// <summary>The API's own command (roadmap item P-020): a user created by an administrator.</summary>
public sealed record CreateUser(string UserName, string Email, string Password, string DisplayName);

/// <summary>
/// The first-run setup's administrator (roadmap item P-024, <c>FirstRunSetupController.cs:187-237</c>): a new user named by the e-mail
/// address, in TdAdministrators, with their e-mail notification settings; or, when the user name exists (a demo user), that user's password
/// reset, their display name set and the administrator role added.
/// </summary>
public sealed record SetUpAdministrator(string Email, string Password, string DisplayName);

/// <summary>
/// The user administration's API for administrators (roadmap item P-020; the original's <c>UserAdministrationController</c>), its posts
/// JSON requests (DEV-7); the routes equal the controller's. The new user form is the register form (the original's
/// <c>UserRegisterViewModel</c> serves both).
/// </summary>
public interface IUserAdministrationApi
{
    [Get("/api/admin/users")]
    Task<UserListDto> GetUsersAsync([Query] int page, CancellationToken cancellationToken);

    [Get("/api/admin/users/{id}")]
    Task<UserEditDto> GetUserAsync(string id, CancellationToken cancellationToken);

    /// <summary>204; 400 with the message of each refusal as problem details.</summary>
    [Post("/api/admin/users/{id}")]
    Task UpdateAsync(string id, [Body] UserAccountForm account, CancellationToken cancellationToken);

    [Post("/api/admin/users/{id}/delete")]
    Task<UserDeletedDto> DeleteAsync(string id, CancellationToken cancellationToken);

    /// <summary>204; 400 with the message of each refusal as problem details.</summary>
    [Post("/api/admin/new-user")]
    Task CreateAsync([Body] Register user, CancellationToken cancellationToken);
}
