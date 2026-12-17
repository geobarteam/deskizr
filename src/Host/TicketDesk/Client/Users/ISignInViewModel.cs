using Deskizr.Contracts.Users;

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
