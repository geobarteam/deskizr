using Deskizr.Contracts.Users;
using Microsoft.AspNetCore.Components;
using ControllerStrings = Deskizr.Contracts.Localization.Controllers.Strings;

namespace Deskizr.Host.TicketDesk.Client.Users;

/// <summary>The outcomes the manage page names in its address (the original's <c>AccountController.AccountMessageId</c>).</summary>
public enum AccountMessageId
{
    ChangePasswordSuccess,
    ProfileSaveSuccess,
    Error,
}

/// <summary>The manage page (<c>AccountController.Manage</c>, <c>AccountController.cs:34-43</c>, and <c>Views/Account/Manage.cshtml</c>).</summary>
public interface IManageViewModel
{
    /// <summary>
    /// The status message of the outcome <paramref name="message"/> names, by the enum's name whatever its case or by its number, as
    /// ASP.NET MVC binds it; null for no outcome or one it does not know.
    /// </summary>
    string? StatusMessage(string? message);
}

public sealed class ManageViewModel : IManageViewModel
{
    public string? StatusMessage(string? message) =>
        Enum.TryParse<AccountMessageId>(message, ignoreCase: true, out var id) ? id switch
        {
            AccountMessageId.ChangePasswordSuccess => ControllerStrings.ChangePasswordSuccess,
            AccountMessageId.ProfileSaveSuccess => ControllerStrings.ProfileSaveSuccess,
            AccountMessageId.Error => ControllerStrings.Error,
            _ => null,
        } : null;
}

/// <summary>
/// The change-password page (<c>AccountController.ChangePassword</c>, <c>AccountController.cs:45-81</c>, and
/// <c>Views/Account/ChangePassword.cshtml</c>): the form, the API's refusal in the validation summary with the fields emptied, and the
/// manage page with its message after a change.
/// </summary>
public interface IChangePasswordViewModel
{
    ChangePassword Model { get; }

    /// <summary>The messages of the API's refusal, shown in the validation summary.</summary>
    IReadOnlyList<string> Errors { get; }

    /// <summary>A new visit of the page: an empty form and no message.</summary>
    void Load();

    /// <summary>A post the form's own rules refused: the API's earlier messages go.</summary>
    void Refused();

    Task SubmitAsync(CancellationToken cancellationToken);
}

public sealed class ChangePasswordViewModel(
    IAccountServiceDelegate account,
    ICurrentUserService currentUser,
    NavigationManager navigation) : IChangePasswordViewModel
{
    public ChangePassword Model { get; } = new();

    public IReadOnlyList<string> Errors { get; private set; } = [];

    public void Load()
    {
        Empty();
        Errors = [];
    }

    public void Refused() => Errors = [];

    public async Task SubmitAsync(CancellationToken cancellationToken)
    {
        var result = await account.ChangePasswordAsync(Model with { }, cancellationToken);

        // The original's password fields never show a value again.
        Empty();
        Errors = result.Errors;
        if (result.Value is { } session)
        {
            await currentUser.SignedInAsync(session, cancellationToken);
            navigation.NavigateTo($"/account/manage?Message={AccountMessageId.ChangePasswordSuccess}");
        }
    }

    private void Empty()
    {
        Model.OldPassword = null;
        Model.NewPassword = null;
        Model.ConfirmPassword = null;
    }
}

/// <summary>
/// The edit-profile page (<c>AccountController.EditProfile</c>, <c>AccountController.cs:83-126</c>, and
/// <c>Views/Account/EditProfile.cshtml</c>): the user's e-mail address and display name, posted without a user name as the original's
/// form does; the API's refusal in the validation summary with the values kept, and the manage page with its message after a save.
/// </summary>
public interface IEditProfileViewModel
{
    ProfileForm Model { get; }

    /// <summary>The messages of the API's refusal, shown in the validation summary.</summary>
    IReadOnlyList<string> Errors { get; }

    Task LoadAsync(CancellationToken cancellationToken);

    /// <summary>A post the form's own rules refused: the API's earlier messages go.</summary>
    void Refused();

    Task SubmitAsync(CancellationToken cancellationToken);
}

public sealed class EditProfileViewModel(
    IAccountServiceDelegate account,
    ICurrentUserService currentUser,
    NavigationManager navigation) : IEditProfileViewModel
{
    public ProfileForm Model { get; } = new();

    public IReadOnlyList<string> Errors { get; private set; } = [];

    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        var profile = await account.GetProfileAsync(cancellationToken);
        Model.Email = profile.Value?.Email;
        Model.DisplayName = profile.Value?.DisplayName;
        Errors = profile.Error is { } error ? [error] : [];
    }

    public void Refused() => Errors = [];

    public async Task SubmitAsync(CancellationToken cancellationToken)
    {
        var result = await account.EditProfileAsync(new EditProfile { Email = Model.Email, DisplayName = Model.DisplayName }, cancellationToken);
        Errors = result.Errors;
        if (result.Value)
        {
            await currentUser.RefreshAsync(cancellationToken);
            navigation.NavigateTo($"/account/manage?Message={AccountMessageId.ProfileSaveSuccess}");
        }
    }
}
