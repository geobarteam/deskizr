using System.ComponentModel.DataAnnotations;
using Deskizr.Contracts.Localization;
using ModelStrings = Deskizr.Contracts.Localization.Models.Strings;

namespace Deskizr.Contracts.Users;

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
