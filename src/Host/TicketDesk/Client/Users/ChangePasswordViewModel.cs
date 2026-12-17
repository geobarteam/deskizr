using Deskizr.Contracts.Users;
using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Users;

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
