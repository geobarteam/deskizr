using Deskizr.Host.TicketDesk.Client.Shared;
using Deskizr.Host.TicketDesk.Client.Tickets;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Deskizr.Host.TicketDesk.Client.Layout;

public sealed partial class MainLayout : IDisposable
{
    private ErrorBoundary? _errorBoundary;
    private bool _authorized;
    private bool _arrived;
    private bool _focusHeading;

    [Inject]
    private IBrowserDocument Document { get; set; } = default!; // set by the injection

    [Inject]
    private ILayoutViewModel Layout { get; set; } = default!; // set by the injection

    [Inject]
    private IProjectMenuViewModel ProjectMenu { get; set; } = default!; // set by the injection

    [Inject]
    private NavigationManager Navigation { get; set; } = default!; // set by the injection

    public void Dispose() => ProjectMenu.Changed -= OnProjectMenuChanged;

    protected override void OnInitialized() => ProjectMenu.Changed += OnProjectMenuChanged;

    // A new page after an error shows again: the boundary recovers on every navigation. A page a role list protects is shown only
    // to a user it allows; any other visitor goes to sign-in or to access denied in its place, as TdAuthorize sends them.
    protected override async Task OnParametersSetAsync()
    {
        _errorBoundary?.Recover();
        _authorized = false;
        var authorizing = Layout.AuthorizeAsync(Navigation.ToBaseRelativePath(Navigation.Uri), CancellationToken.None);

        // The router's FocusOnNavigate looks for the heading once, straight after a navigation. A link followed while the API is still
        // asked who the visitor is shows its page later, so the heading gets the focus then; the page a visitor arrives on does not.
        _focusHeading = _arrived && !authorizing.IsCompleted;
        _arrived = true;
        var redirect = await authorizing;
        if (redirect is not null)
        {
            Navigation.NavigateTo(redirect, replace: true);
            return;
        }

        _authorized = true;

        // The project menu is the top bar's, which a signed-in user has on every page (NavigationController.ProjectMenu, a child action
        // of the layout): asked for again on each page, as the original renders it again on each.
        if (Layout.User is not null)
        {
            await ProjectMenu.LoadAsync(CancellationToken.None);
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_focusHeading && _authorized)
        {
            _focusHeading = false;
            await Document.FocusMainHeadingAsync();
        }
    }

    // The choice is made in the top bar, outside this layout: a failed one puts the error page in the place of the page.
    private void OnProjectMenuChanged() => _ = InvokeAsync(StateHasChanged);
}
