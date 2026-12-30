using Deskizr.Host.TicketDesk.Client.Shared;
using Deskizr.Host.TicketDesk.Client.Tickets;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace Deskizr.Host.TicketDesk.Client.Layout;

public sealed partial class MainLayout : IAsyncDisposable
{
    private const string ProjectMenuName = "project";

    private ErrorBoundary? _errorBoundary;
    private DotNetObjectReference<MainLayout>? _self;
    private IJSObjectReference? _module;
    private bool _authorized;

    [Inject]
    private ILayoutViewModel Layout { get; set; } = default!; // set by the injection

    [Inject]
    private IProjectMenuViewModel ProjectMenu { get; set; } = default!; // set by the injection

    [Inject]
    private NavigationManager Navigation { get; set; } = default!; // set by the injection

    [Inject]
    private IJSRuntime JS { get; set; } = default!; // set by the injection

    [JSInvokable]
    public Task CloseMenusAsync() => InvokeAsync(() =>
    {
        Layout.CloseMenus();
        StateHasChanged();
    });

    public async ValueTask DisposeAsync()
    {
        Layout.UserChanged -= OnUserChanged;
        _self?.Dispose();
        if (_module is not null)
        {
            await _module.DisposeAsync();
        }
    }

    protected override void OnInitialized() => Layout.UserChanged += OnUserChanged;

    // A new page after an error shows again: the boundary recovers on every navigation. A page a role list protects is shown only
    // to a user it allows; any other visitor goes to sign-in or to access denied in its place, as TdAuthorize sends them.
    protected override async Task OnParametersSetAsync()
    {
        _errorBoundary?.Recover();
        _authorized = false;
        var redirect = await Layout.AuthorizeAsync(Navigation.ToBaseRelativePath(Navigation.Uri), CancellationToken.None);
        if (redirect is not null)
        {
            Navigation.NavigateTo(redirect, replace: true);
            return;
        }

        _authorized = true;

        // The project menu is the bar's, which a signed-in user has on every page (NavigationController.ProjectMenu, a child action of
        // the layout): asked for again on each page, as the original renders it again on each.
        if (Layout.User is not null)
        {
            await ProjectMenu.LoadAsync(CancellationToken.None);
        }
    }

    // The browser reports a click outside the menus (wwwroot/js/layout.js), as Bootstrap's dropdown script does in the original.
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            _self = DotNetObjectReference.Create(this);
            _module = await JS.InvokeAsync<IJSObjectReference>("import", "./js/layout.js");
            await _module.InvokeVoidAsync("closeMenusOnOutsideClick", _self);
        }
    }

    private async Task ChangeProjectAsync(int projectId)
    {
        Layout.CloseAll();
        await ProjectMenu.ChangeAsync(projectId, CancellationToken.None);
    }

    private void OnUserChanged() => _ = InvokeAsync(StateHasChanged);

    private Task SignOutAsync() => Layout.SignOutAsync(CancellationToken.None);

    private string Open(string menu) => Layout.IsOpen(menu) ? "open" : string.Empty;

    private string Active(string entry) => Layout.IsActive(entry, Navigation.ToBaseRelativePath(Navigation.Uri)) ? "active" : string.Empty;
}
