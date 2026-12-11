using System.ComponentModel.DataAnnotations;
using Deskizr.Contracts.Localization;
using Refit;
using ModelStrings = Deskizr.Contracts.Localization.Models.Strings;

namespace Deskizr.Contracts.Users;

/// <summary>
/// The change-password form (the original's <c>AccountPasswordViewModel</c>, <c>TicketDesk.Web.Client/Models/AccountViewModel.cs:26-43</c>):
/// the same fields, labels and messages, from the same resources, on the client's form and on the API.
/// </summary>
public sealed record ChangePassword
{
    [Required(ErrorMessageResourceName = nameof(Validation.FieldRequired), ErrorMessageResourceType = typeof(Validation))]
    [DataType(DataType.Password)]
    [Display(Name = nameof(ModelStrings.CurrentPassword), ResourceType = typeof(ModelStrings))]
    public string? OldPassword { get; set; }

    [Required(ErrorMessageResourceName = nameof(Validation.FieldRequired), ErrorMessageResourceType = typeof(Validation))]
    [StringLength(100, ErrorMessageResourceName = nameof(Validation.FieldMinimumLength), ErrorMessageResourceType = typeof(Validation), MinimumLength = 6)]
    [DataType(DataType.Password)]
    [Display(Name = nameof(ModelStrings.NewPassword), ResourceType = typeof(ModelStrings))]
    public string? NewPassword { get; set; }

    [DataType(DataType.Password)]
    [Display(Name = nameof(ModelStrings.ConfirmNewPassword), ResourceType = typeof(ModelStrings))]
    [Compare(nameof(NewPassword), ErrorMessageResourceName = nameof(ModelStrings.NewConfirmationDoNotMatch), ErrorMessageResourceType = typeof(ModelStrings))]
    public string? ConfirmPassword { get; set; }
}

/// <summary>
/// The edit-profile form as the user fills it in (<c>Views/Account/EditProfile.cshtml</c>): the e-mail address and the display name, with
/// the messages of the original's <c>AccountProfileViewModel</c> (<c>AccountViewModel.cs:45-61</c>). The original's form has no field
/// for the user name; the port's page adds the signed-in user's to the post (DEV-29).
/// </summary>
public sealed record ProfileForm
{
    [Required(ErrorMessageResourceName = nameof(Validation.FieldRequired), ErrorMessageResourceType = typeof(Validation))]
    [EmailAddress(ErrorMessage = null, ErrorMessageResourceName = nameof(Validation.InvalidEmail), ErrorMessageResourceType = typeof(Validation))]
    [Display(Name = nameof(ModelStrings.Email), ResourceType = typeof(ModelStrings))]
    public string? Email { get; set; }

    [Required(ErrorMessageResourceName = nameof(Validation.FieldRequired), ErrorMessageResourceType = typeof(Validation))]
    [StringLength(100, ErrorMessageResourceName = nameof(Validation.FieldMaximumLength), ErrorMessageResourceType = typeof(Validation))]
    [Display(Name = nameof(ModelStrings.DisplayName), ResourceType = typeof(ModelStrings))]
    public string? DisplayName { get; set; }
}

/// <summary>
/// The edit-profile post (the original's <c>AccountProfileViewModel</c>, <c>AccountViewModel.cs:45-61</c>): the user name is required, as
/// there; the original's form sends none and can never save, the port's page sends the signed-in user's (DEV-29). The user name is
/// never changed: the profile is the signed-in user's.
/// </summary>
public sealed record EditProfile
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
    [StringLength(100, ErrorMessageResourceName = nameof(Validation.FieldMaximumLength), ErrorMessageResourceType = typeof(Validation))]
    [Display(Name = nameof(ModelStrings.DisplayName), ResourceType = typeof(ModelStrings))]
    public string? DisplayName { get; set; }
}

/// <summary>The API's own command: the signed-in user's password changed, their current session kept (<c>AccountController.cs:53-81</c>).</summary>
public sealed record ChangeOwnPassword(string UserId, string SessionToken, string OldPassword, string NewPassword, bool DemoMode);

/// <summary>The API's own command: the signed-in user's e-mail address and display name changed (<c>AccountController.cs:93-126</c>).</summary>
public sealed record EditOwnProfile(string UserId, string Email, string DisplayName, bool DemoMode);

/// <summary>The API's own query: the signed-in user's profile.</summary>
public sealed record GetOwnProfile(string UserId);

/// <summary>What the edit-profile page shows (<c>AccountController.cs:84-89</c>).</summary>
public sealed record ProfileDto(string UserName, string? Email, string DisplayName);

/// <summary>The signed-in user's own account (roadmap item P-005, DEV-7: JSON requests): the routes equal the controller's.</summary>
public interface IAccountApi
{
    [Get("/api/account/profile")]
    Task<ProfileDto> GetProfileAsync(CancellationToken cancellationToken);

    /// <summary>200 with the session, kept for the browser session; 400 with the message of each refusal as problem details.</summary>
    [Post("/api/account/change-password")]
    Task<SessionDto> ChangePasswordAsync([Body] ChangePassword command, CancellationToken cancellationToken);

    /// <summary>204; 400 with the message of each refusal as problem details.</summary>
    [Post("/api/account/edit-profile")]
    Task EditProfileAsync([Body] EditProfile command, CancellationToken cancellationToken);
}
