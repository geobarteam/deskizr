using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Tickets.Pages;

public sealed partial class SearchManagerPage
{
    [Inject]
    private ISearchManagerViewModel ViewModel { get; set; } = default!;
}
