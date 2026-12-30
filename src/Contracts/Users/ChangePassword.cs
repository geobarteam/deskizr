using System.ComponentModel.DataAnnotations;
using Deskizr.Contracts.Localization;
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
