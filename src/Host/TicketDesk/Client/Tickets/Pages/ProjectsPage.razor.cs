using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Tickets.Pages;

public sealed partial class ProjectsPage
{
    [Inject]
    private IProjectListViewModel ViewModel { get; set; } = default!;

    protected override Task OnInitializedAsync() => ViewModel.LoadAsync();
}
