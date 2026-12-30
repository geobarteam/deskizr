using Deskizr.Contracts.Users;
using Microsoft.AspNetCore.Components;
using ControllerStrings = Deskizr.Contracts.Localization.Controllers.Strings;

namespace Deskizr.Host.TicketDesk.Client.Users;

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
