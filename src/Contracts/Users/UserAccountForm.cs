using System.ComponentModel.DataAnnotations;
using Deskizr.Contracts.Localization;
using ModelStrings = Deskizr.Contracts.Localization.Models.Strings;

namespace Deskizr.Contracts.Users;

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
