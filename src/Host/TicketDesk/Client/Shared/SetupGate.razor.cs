using Deskizr.Host.TicketDesk.Client.Layout;
using Deskizr.Host.TicketDesk.Client.Tickets;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;

namespace Deskizr.Host.TicketDesk.Client.Shared;

public sealed partial class SetupGate : IDisposable
{
    private const string SetupPath = "first-run-setup";

    private bool _changed;
    private bool _checked;
    private bool _needsSetup;

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>The frame around the gate, told whether the setup is needed.</summary>
    [CascadingParameter]
    private AppFrame? Frame { get; set; }

    [Inject]
    private ISetupGateViewModel Gate { get; set; } = default!; // set by the injection

    [Inject]
    private NavigationManager Navigation { get; set; } = default!; // set by the injection

    /// <summary>True when the current address is the first-run setup's.</summary>
    internal static bool IsSetupAddress(NavigationManager navigation) =>
        navigation.ToBaseRelativePath(navigation.Uri).StartsWith(SetupPath, StringComparison.OrdinalIgnoreCase);

    public void Dispose() => Navigation.LocationChanged -= OnLocationChanged;

    protected override async Task OnInitializedAsync()
    {
        Navigation.LocationChanged += OnLocationChanged;
        if (Frame?.NeedsSetup is { } known)
        {
            // The frame put this gate in the place of the one that asked: the answer is known.
            _needsSetup = known;
            _checked = true;
            return;
        }

        await CheckAsync();
    }

    // Rendered again only when the answer changes, whatever renders around the gate: a render of the router in the middle of its own
    // navigation would disturb the page it is showing, and make the layout check the right to it once more during a redirect.
    protected override bool ShouldRender()
    {
        var changed = _changed;
        _changed = false;
        return changed;
    }

    private void OnLocationChanged(object? sender, LocationChangedEventArgs e) => _ = InvokeAsync(async () =>
    {
        await CheckAsync();
        StateHasChanged();
    });

    private async Task CheckAsync()
    {
        var needsSetup = await Gate.NeedsSetupAsync(CancellationToken.None);
        _changed |= !_checked || needsSetup != _needsSetup;
        _needsSetup = needsSetup;
        _checked = true;
        Frame?.SetNeedsSetup(_needsSetup);
        if (_needsSetup && !IsSetupAddress(Navigation))
        {
            Navigation.NavigateTo(SetupPath, replace: true);
        }
    }
}
