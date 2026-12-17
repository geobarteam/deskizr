using Deskizr.Contracts.Users;
using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Users;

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
