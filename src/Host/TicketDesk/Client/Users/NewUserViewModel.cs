using Deskizr.Contracts.Users;
using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Users;

public sealed class NewUserViewModel(IUserAdministrationServiceDelegate users, NavigationManager navigation) : INewUserViewModel
{
    public Register Model { get; } = new();

    public IReadOnlyList<string> Errors { get; private set; } = [];

    public void Refused() => Errors = [];

    public async Task SubmitAsync()
    {
        Errors = await users.CreateAsync(Model with { }, CancellationToken.None);
        if (Errors.Count > 0)
        {
            // The original's password fields never show a value again.
            Model.Password = null;
            Model.ConfirmPassword = null;
            return;
        }

        navigation.NavigateTo(UserPages.List);
    }
}
