using Deskizr.Contracts.Users;
using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Users;

/// <summary>
/// The register page (roadmap item P-006; the original's <c>UserController.Register</c>, <c>UserController.cs:54-112</c>, and
/// <c>Views/User/Register.cshtml</c>): home while registration is off; the form, the API's refusal in the validation summary with the
/// password fields emptied and the rest kept, and home, signed in, after a registration.
/// </summary>
public interface IRegisterViewModel
{
    Register Model { get; }

    /// <summary>True once the API said registration is on: the page shows its form.</summary>
    bool Shown { get; }

    /// <summary>The messages of the API's refusal, shown in the validation summary.</summary>
    IReadOnlyList<string> Errors { get; }

    /// <summary>A new visit of the page: an empty form; home while registration is off.</summary>
    Task LoadAsync(CancellationToken cancellationToken);

    /// <summary>A post the form's own rules refused: the API's earlier messages go.</summary>
    void Refused();

    Task SubmitAsync(CancellationToken cancellationToken);
}

public sealed class RegisterViewModel(
    IAuthServiceDelegate auth,
    ICurrentUserService currentUser,
    NavigationManager navigation) : IRegisterViewModel
{
    public Register Model { get; } = new();

    public bool Shown { get; private set; }

    public IReadOnlyList<string> Errors { get; private set; } = [];

    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        Model.UserName = null;
        Model.Email = null;
        Model.DisplayName = null;
        EmptyPasswords();
        Errors = [];
        Shown = await auth.IsRegisterEnabledAsync(cancellationToken);
        if (!Shown)
        {
            navigation.NavigateTo("/", replace: true);
        }
    }

    public void Refused() => Errors = [];

    public async Task SubmitAsync(CancellationToken cancellationToken)
    {
        var result = await auth.RegisterAsync(Model with { }, cancellationToken);

        // The original's password fields never show a value again.
        EmptyPasswords();
        Errors = result.Errors;
        if (result.Value is { } session)
        {
            await currentUser.SignedInAsync(session, cancellationToken);
            navigation.NavigateTo("/");
        }
    }

    private void EmptyPasswords()
    {
        Model.Password = null;
        Model.ConfirmPassword = null;
    }
}
