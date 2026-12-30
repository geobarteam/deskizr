using System.ComponentModel.DataAnnotations;
using Deskizr.Contracts.Localization;
using ModelStrings = Deskizr.Contracts.Localization.Models.Strings;

namespace Deskizr.Contracts.Users;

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
