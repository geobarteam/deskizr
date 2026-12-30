using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Tickets.Pages;

public sealed partial class ApplicationSettingsPage
{
    [Inject]
    private IApplicationSettingsViewModel ViewModel { get; set; } = default!;

    protected override Task OnInitializedAsync() => ViewModel.LoadAsync();

    protected override Task OnAfterRenderAsync(bool firstRender) => ViewModel.ShowListsAsync();

    public async ValueTask DisposeAsync() => await ViewModel.StopAsync();
}
