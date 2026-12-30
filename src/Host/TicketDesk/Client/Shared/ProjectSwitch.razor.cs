using Deskizr.Host.TicketDesk.Client.Tickets;
using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Shared;

public sealed partial class ProjectSwitch : IDisposable
{
    [Inject]
    private IProjectMenuViewModel ProjectMenu { get; set; } = default!; // set by the injection

    public void Dispose() => ProjectMenu.Changed -= OnChanged;

    // The shared layout asks the API for the menu, on each page: the switch is told when the answer is there.
    protected override void OnInitialized() => ProjectMenu.Changed += OnChanged;

    private void OnChanged() => _ = InvokeAsync(StateHasChanged);
}
