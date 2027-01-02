using Deskizr.Contracts.Localization.Views.Shared;
using Deskizr.Host.TicketDesk.Client.Shared;
using Digiverse.DesignSystem.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using MudBlazor;

namespace Deskizr.Host.TicketDesk.Client.Layout;

public sealed partial class AppFrame : IDisposable
{
    private bool _atSetup;
    private IReadOnlyList<DvMenuItem> _userMenu = [];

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

    private DvUser? SignedInUser => Layout.User is { } user ? new DvUser { DisplayName = user.DisplayName } : null;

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

    public void Dispose()
    {
        Navigation.LocationChanged -= OnLocationChanged;
        Layout.UserChanged -= OnUserChanged;
    }

    protected override void OnInitialized()
    {
        _atSetup = SetupGate.IsSetupAddress(Navigation);
        _userMenu =
        [
            new DvMenuItem { Text = _Layout.MyAccount, Icon = Icons.Material.Outlined.Person, Href = "/account/manage" },
            // A link that signed out with a GET on the original, now a JSON request to the API (DEV-7).
            new DvMenuItem { Text = _Layout.LogOff, Icon = Icons.Material.Outlined.Logout, OnClick = () => Layout.SignOutAsync(CancellationToken.None) },
        ];
        Navigation.LocationChanged += OnLocationChanged;
        Layout.UserChanged += OnUserChanged;
    }

    // The entry of the new page is marked, and the shell comes or goes; the gate inside does not render again with the frame.
    private void OnLocationChanged(object? sender, LocationChangedEventArgs e) => _ = InvokeAsync(() =>
    {
        _atSetup = SetupGate.IsSetupAddress(Navigation);
        StateHasChanged();
    });

    private void OnUserChanged() => _ = InvokeAsync(StateHasChanged);
}
