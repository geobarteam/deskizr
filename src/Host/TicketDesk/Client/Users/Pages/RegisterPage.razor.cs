using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Users.Pages;

public sealed partial class RegisterPage
{
    /// <summary>
    /// How many answers the API gave. Each empties the password, and its two fields are new with it: MudBlazor takes a value emptied in the same field for a
    /// change of the user's and would say that the password is required.
    /// </summary>
    private int _answers;

    [Inject]
    private IRegisterViewModel ViewModel { get; set; } = default!;

    protected override Task OnInitializedAsync() => ViewModel.LoadAsync(CancellationToken.None);

    private async Task SubmitAsync()
    {
        await ViewModel.SubmitAsync(CancellationToken.None);
        _answers++;
    }
}
