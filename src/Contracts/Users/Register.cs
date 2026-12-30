using System.ComponentModel.DataAnnotations;
using Deskizr.Contracts.Localization;
using ModelStrings = Deskizr.Contracts.Localization.Models.Strings;

namespace Deskizr.Contracts.Users;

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
