using Deskizr.Host.TicketDesk.Client.Users;
using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Users.Pages;

public sealed partial class SignInPage
{
    [Inject]
    private ISignInViewModel ViewModel { get; set; } = default!;

    /// <summary>Where to go after the sign-in, as the original's <c>returnUrl</c> (the cookie middleware's <c>ReturnUrl</c>).</summary>
    [SupplyParameterFromQuery(Name = "ReturnUrl")]
    public string? ReturnUrl { get; set; }

    protected override Task OnInitializedAsync() => ViewModel.LoadAsync(CancellationToken.None);

    private Task SubmitAsync() => ViewModel.SubmitAsync(ReturnUrl, CancellationToken.None);
}
