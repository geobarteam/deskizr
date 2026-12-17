using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Home.Pages;

public sealed partial class HomePage
{
    [Inject]
    private IHomeViewModel ViewModel { get; set; } = default!;

    protected override Task OnInitializedAsync() => ViewModel.LoadAsync(CancellationToken.None);
}
