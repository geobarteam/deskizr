using Deskizr.Contracts.Users;
using Deskizr.Host.TicketDesk.Client.Shared;
using Microsoft.AspNetCore.Components;
using ControllerStrings = Deskizr.Contracts.Localization.Controllers.Strings;

namespace Deskizr.Host.TicketDesk.Client.Users;

/// <summary>
/// The sign-in page (the original's <c>UserController.SignIn</c>, <c>UserController.cs:114-191</c>, and <c>Views/User/Signin.cshtml</c>):
/// the form, the demo users in demo mode, the register link when registration is on, the invalid attempt, the lockout, and the way
/// to the return URL after a sign-in.
/// </summary>
public interface ISignInViewModel
{
    SignIn Model { get; }

    bool DemoMode { get; }

    bool RegisterEnabled { get; }

    /// <summary>The message of the validation summary after a failed sign-in, or null.</summary>
    string? Error { get; }

    /// <summary>True once the account was found locked out: the page shows the lockout view.</summary>
    bool LockedOut { get; }

    Task LoadAsync(CancellationToken cancellationToken);

    /// <summary>Signs in; on success goes to <paramref name="returnUrl"/> when it is local, home otherwise.</summary>
    Task SubmitAsync(string? returnUrl, CancellationToken cancellationToken);
}

public sealed class SignInViewModel(
    IAuthServiceDelegate auth,
    ICurrentUserService currentUser,
    NavigationManager navigation) : ISignInViewModel
{
    public SignIn Model { get; } = new();

    public bool DemoMode { get; private set; }

    public bool RegisterEnabled { get; private set; }

    public string? Error { get; private set; }

    public bool LockedOut { get; private set; }

    /// <summary>A new visit of the page: an empty form, no message, and the demo mode and the registration setting from the API.</summary>
    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        Model.UserNameOrEmail = null;
        Model.Password = null;
        Model.RememberMe = false;
        Error = null;
        LockedOut = false;
        DemoMode = await auth.IsDemoModeAsync(cancellationToken);
        RegisterEnabled = await auth.IsRegisterEnabledAsync(cancellationToken);
    }

    public async Task SubmitAsync(string? returnUrl, CancellationToken cancellationToken)
    {
        var (outcome, session) = await auth.SignInAsync(Model, cancellationToken);
        if (outcome == SignInOutcome.SignedIn)
        {
            await currentUser.SignedInAsync(session!, cancellationToken);
            navigation.NavigateTo(PageAuthorization.IsLocalUrl(returnUrl) ? returnUrl!.TrimStart('~') : "/");
            return;
        }

        // The original shows the form again with the user name kept and the password field empty.
        Model.Password = null;
        LockedOut = outcome == SignInOutcome.LockedOut;
        Error = outcome == SignInOutcome.Failed ? Shared.Services.ServiceCalls.Unreachable : ControllerStrings.InvalidLoginAttempt;
    }
}
