using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Shared;

public sealed partial class LanguageMenu
{
    [Inject]
    private ILayoutViewModel Layout { get; set; } = default!; // set by the injection
}
