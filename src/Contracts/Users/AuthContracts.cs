using System.ComponentModel.DataAnnotations;
using Deskizr.Contracts.Localization;
using Refit;
using ModelStrings = Deskizr.Contracts.Localization.Models.Strings;

namespace Deskizr.Contracts.Users;

/// <summary>
/// The sign-in form (the original's <c>UserSignInViewModel</c>, <c>TicketDesk.Web.Client/Models/UserViewModel.cs:49-62</c>): the same
/// fields, labels and required messages, from the same resources, on the client's form and on the API.
/// </summary>
public sealed record SignIn
{
    [Required(ErrorMessageResourceName = nameof(Validation.FieldRequired), ErrorMessageResourceType = typeof(Validation))]
    [Display(Name = nameof(ModelStrings.UserNameOrEmail), ResourceType = typeof(ModelStrings))]
    public string? UserNameOrEmail { get; set; }

    [Required(ErrorMessageResourceName = nameof(Validation.FieldRequired), ErrorMessageResourceType = typeof(Validation))]
    [DataType(DataType.Password)]
    [Display(Name = nameof(ModelStrings.Password), ResourceType = typeof(ModelStrings))]
    public string? Password { get; set; }

    [Display(Name = nameof(ModelStrings.RememberMe), ResourceType = typeof(ModelStrings))]
    public bool RememberMe { get; set; }
}

/// <summary>The API's own command: the session of this token is signed out (revoked).</summary>
public sealed record SignOutSession(string Token);

/// <summary>The API's own command, on every request that carries a session token: who it is, and the session slid forward.</summary>
public sealed record AuthenticateSession(string Token);

/// <summary>The user of a valid session, and the session's expiry after it slid.</summary>
public sealed record SessionUserDto(string UserId, string UserName, string DisplayName, IReadOnlyList<string> Roles, bool Persistent, DateTimeOffset Expires);

/// <summary>A sign-in that succeeded:the session token for a browser that blocks the API's cookie, and when it expires.</summary>
public sealed record SessionDto(string Token, DateTimeOffset Expires, bool Persistent);

/// <summary>
/// What the sign-in page and the layout show: the demo users' credentials when the API runs in demo mode (<c>Signin.cshtml:23-34</c>),
/// and the links to the register page when registration is on (<c>Signin.cshtml:61-65</c>, <c>_UserMenu.cshtml:38-41</c>; the original's
/// <c>ticketdesk:RegisterEnabled</c>, roadmap item P-006).
/// </summary>
public sealed record SignInOptionsDto(bool DemoMode, bool RegisterEnabled);

/// <summary>
/// The register form (the original's <c>UserRegisterViewModel</c>, <c>TicketDesk.Web.Client/Models/UserViewModel.cs:20-47</c>): the same
/// fields, labels and messages, from the same resources, on the client's form and on the API, in the order of the page's fields
/// (<c>Views/User/Register.cshtml</c>), which is the order of the validation summary.
/// </summary>
public sealed record Register
{
    [Required(ErrorMessageResourceName = nameof(Validation.FieldRequired), ErrorMessageResourceType = typeof(Validation))]
    [StringLength(100, ErrorMessageResourceName = nameof(Validation.FieldMaximumLength), ErrorMessageResourceType = typeof(Validation))]
    [Display(Name = nameof(ModelStrings.UserName), ResourceType = typeof(ModelStrings))]
    public string? UserName { get; set; }

    [Required(ErrorMessageResourceName = nameof(Validation.FieldRequired), ErrorMessageResourceType = typeof(Validation))]
    [EmailAddress(ErrorMessage = null, ErrorMessageResourceName = nameof(Validation.InvalidEmail), ErrorMessageResourceType = typeof(Validation))]
    [Display(Name = nameof(ModelStrings.Email), ResourceType = typeof(ModelStrings))]
    public string? Email { get; set; }

    [Required(ErrorMessageResourceName = nameof(Validation.FieldRequired), ErrorMessageResourceType = typeof(Validation))]
    [StringLength(100, ErrorMessageResourceName = nameof(Validation.FieldMinimumLength), ErrorMessageResourceType = typeof(Validation), MinimumLength = 6)]
    [DataType(DataType.Password)]
    [Display(Name = nameof(ModelStrings.Password), ResourceType = typeof(ModelStrings))]
    public string? Password { get; set; }

    [DataType(DataType.Password)]
    [Display(Name = nameof(ModelStrings.ConfirmPassword), ResourceType = typeof(ModelStrings))]
    [Compare(nameof(Password), ErrorMessageResourceName = nameof(ModelStrings.ConfirmationDoNotMatch), ErrorMessageResourceType = typeof(ModelStrings))]
    public string? ConfirmPassword { get; set; }

    [Required(ErrorMessageResourceName = nameof(Validation.FieldRequired), ErrorMessageResourceType = typeof(Validation))]
    [StringLength(100, ErrorMessageResourceName = nameof(Validation.FieldMaximumLength), ErrorMessageResourceType = typeof(Validation))]
    [Display(Name = nameof(ModelStrings.DisplayName), ResourceType = typeof(ModelStrings))]
    public string? DisplayName { get; set; }
}

/// <summary>
/// The API's own command: a visitor registers (<c>UserController.cs:68-112</c>); refused while registration is off (DEV-9).
/// </summary>
public sealed record RegisterUser(string UserName, string Email, string Password, string DisplayName, bool RegisterEnabled);

/// <summary>The signed-in user, as the layout shows them and the pages' role lists read them.</summary>
public sealed record CurrentUserDto(string UserName, string DisplayName, IReadOnlyList<string> Roles);

/// <summary>Who is signed in, sign-in and sign-out (DEV-6, DEV-7): the routes equal the controller's.</summary>
public interface IAuthApi
{
    /// <summary>200 with the session; 400 for an invalid login attempt or a missing field; 403 while the account is locked out.</summary>
    [Post("/api/auth/sign-in")]
    Task<IApiResponse<SessionDto>> SignInAsync([Body] SignIn command, CancellationToken cancellationToken);

    [Post("/api/auth/sign-out")]
    Task SignOutAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Public: a visitor registers. 200 with the session of the new user, signed in for the browser session; 400 with the message of each
    /// refusal as problem details; 403 while registration is off (DEV-9).
    /// </summary>
    [Post("/api/auth/register")]
    Task<SessionDto> RegisterAsync([Body] Register command, CancellationToken cancellationToken);

    /// <summary>Public: what the sign-in page and the layout show (the demo users in demo mode, the register links).</summary>
    [Get("/api/auth/sign-in-options")]
    Task<SignInOptionsDto> GetSignInOptionsAsync(CancellationToken cancellationToken);

    /// <summary>The signed-in user, or 401.</summary>
    [Get("/api/auth/me")]
    Task<IApiResponse<CurrentUserDto>> GetCurrentUserAsync(CancellationToken cancellationToken);
}

/// <summary>The four roles of TicketDesk (<c>TicketDesk.Web.Identity/TicketDeskRoleManager.cs</c>).</summary>
public static class TicketDeskRoles
{
    public const string Administrators = "TdAdministrators";
    public const string HelpDeskUsers = "TdHelpDeskUsers";
    public const string InternalUsers = "TdInternalUsers";
    public const string PendingUsers = "TdPendingUsers";
}

/// <summary>
/// The role lists of the original's <c>TdAuthorize</c> attributes, one policy each, for the API's controllers and the client's pages:
/// any signed-in user (<c>AccountController</c>, <c>UserController</c>), the ticket users (<c>TicketController</c>,
/// <c>TicketCenterController</c>, <c>TicketActivityController</c>, <c>SearchController</c>, <c>FileController</c>,
/// <c>AutoCompleteController</c>) and the administrators (the controllers under <c>/admin</c>).
/// </summary>
public static class TicketDeskPolicies
{
    public const string SignedIn = "SignedIn";
    public const string TicketUsers = "TicketUsers";
    public const string Administrators = "Administrators";

    /// <summary>The roles each policy allows; a policy without roles allows every signed-in user.</summary>
    public static IReadOnlyDictionary<string, IReadOnlyList<string>> Roles { get; } = new Dictionary<string, IReadOnlyList<string>>
    {
        [SignedIn] = [],
        [TicketUsers] = [TicketDeskRoles.InternalUsers, TicketDeskRoles.HelpDeskUsers, TicketDeskRoles.Administrators],
        [Administrators] = [TicketDeskRoles.Administrators],
    };

    /// <summary>True when a user in <paramref name="userRoles"/> meets <paramref name="policy"/>.</summary>
    public static bool Allows(string policy, IEnumerable<string> userRoles)
    {
        var required = Roles[policy];
        return required.Count == 0 || userRoles.Any(required.Contains);
    }
}
