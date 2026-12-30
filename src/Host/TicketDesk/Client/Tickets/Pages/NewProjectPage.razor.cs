using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Tickets.Pages;

public sealed partial class NewProjectPage
{
    [Inject]
    private INewProjectViewModel ViewModel { get; set; } = default!;
}
