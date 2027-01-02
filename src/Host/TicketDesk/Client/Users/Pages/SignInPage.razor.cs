using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Users.Pages;

public sealed partial class SignInPage
{
    /// <summary>
    /// How many answers the API gave. Each empties the password, and its field is new with it: MudBlazor takes a value emptied in the same field for a
    /// change of the user's and would say that the password is required.
    /// </summary>
    private int _answers;

    [Inject]
    private ISignInViewModel ViewModel { get; set; } = default!;

    /// <summary>Where to go after the sign-in, as the original's <c>returnUrl</c> (the cookie middleware's <c>ReturnUrl</c>).</summary>
    [SupplyParameterFromQuery(Name = "ReturnUrl")]
    public string? ReturnUrl { get; set; }

    protected override Task OnInitializedAsync() => ViewModel.LoadAsync(CancellationToken.None);

    private async Task SubmitAsync()
    {
        await ViewModel.SubmitAsync(ReturnUrl, CancellationToken.None);
        _answers++;
    }
}
