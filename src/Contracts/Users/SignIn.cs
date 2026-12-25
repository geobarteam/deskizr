using System.ComponentModel.DataAnnotations;
using Deskizr.Contracts.Localization;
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
