using Deskizr.Host.TicketDesk.Client.Shared;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;

namespace Deskizr.Host.TicketDesk.Client.Layout;

public sealed partial class AppFrame : IDisposable
{
    private bool _atSetup;

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>
    /// Whether the first-run setup is needed, as the gate learnt it from the API; null until then. It stands here because the gate is
    /// created anew when the shell comes or goes, and must not ask again.
    /// </summary>
    public bool? NeedsSetup { get; private set; }

    [Inject]
    private ILayoutViewModel Layout { get; set; } = default!; // set by the injection

    [Inject]
    private NavigationManager Navigation { get; set; } = default!; // set by the injection

    private bool ShellShown => NeedsSetup is false && !_atSetup;

    /// <summary>The gate's answer: the shell shows once the setup is not needed.</summary>
    public void SetNeedsSetup(bool needsSetup)
    {
        if (NeedsSetup == needsSetup)
        {
            return;
        }

        NeedsSetup = needsSetup;
        StateHasChanged();
    }

    public void Dispose() => Navigation.LocationChanged -= OnLocationChanged;

    protected override void OnInitialized()
    {
        _atSetup = SetupGate.IsSetupAddress(Navigation);
        Navigation.LocationChanged += OnLocationChanged;
    }

    // Rendered again only when the shell comes or goes: the router renders its own navigations.
    private void OnLocationChanged(object? sender, LocationChangedEventArgs e) => _ = InvokeAsync(() =>
    {
        var atSetup = SetupGate.IsSetupAddress(Navigation);
        if (atSetup != _atSetup)
        {
            _atSetup = atSetup;
            StateHasChanged();
        }
    });
}
