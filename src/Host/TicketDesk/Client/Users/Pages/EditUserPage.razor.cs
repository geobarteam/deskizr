using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Users.Pages;

public sealed partial class EditUserPage
{
    [Parameter]
    public string Id { get; set; } = default!;

    [Inject]
    private IEditUserViewModel ViewModel { get; set; } = default!;

    protected override Task OnParametersSetAsync() => ViewModel.LoadAsync(Id);

    protected override Task OnAfterRenderAsync(bool firstRender) => ViewModel.ShowRolesAsync();

    public async ValueTask DisposeAsync() => await ViewModel.StopAsync();
}
