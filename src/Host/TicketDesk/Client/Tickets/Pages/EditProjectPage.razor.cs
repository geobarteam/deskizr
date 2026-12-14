using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Tickets.Pages;

public sealed partial class EditProjectPage
{
    [Parameter]
    public int ProjectId { get; set; }

    [Inject]
    private IEditProjectViewModel ViewModel { get; set; } = default!;

    protected override Task OnParametersSetAsync() => ViewModel.LoadAsync(ProjectId);
}
