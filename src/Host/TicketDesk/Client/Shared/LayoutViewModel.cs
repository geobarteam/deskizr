using System.Globalization;
using Deskizr.Contracts.Localization;
using Deskizr.Contracts.Users;
using Deskizr.Host.TicketDesk.Client.Users;
using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Shared;

/// <summary>
/// What the shared layout shows and which of its menus is open (the original's <c>Views/Shared/_Layout.cshtml</c> and its
/// partials, with Bootstrap's dropdown and collapse in place of its script): the home link when the home page is on, the
/// register link when registration is on (the API's setting, as it is the original's server's), the languages, and the year of the footer.
/// </summary>
public interface ILayoutViewModel
{
    bool HomeEnabled { get; }

    bool RegisterEnabled { get; }

    IReadOnlyList<KeyValuePair<string, string>> Cultures { get; }

    /// <summary>The year the footer's copyright runs to: the current year where the page is shown.</summary>
    int Year { get; }

    /// <summary>True when the collapsed menu of a small screen is shown.</summary>
    bool Expanded { get; }

    bool IsOpen(string menu);

    /// <summary>Opens the menu, closing any other; closes it when it is open.</summary>
    void Toggle(string menu);

    void ToggleExpanded();

    /// <summary>Closes every menu, as a click on one of their links does.</summary>
    void CloseAll();

    /// <summary>Closes the open menu and leaves the small-screen menu as it is, as a click outside the menus does.</summary>
    void CloseMenus();

    /// <summary>True when <paramref name="entry"/> is the current page's menu entry at <paramref name="path"/>, the address relative to the base.</summary>
    bool IsActive(string entry, string path);

    /// <summary>The signed-in user, or null for an anonymous visitor (the original's <c>User.Identity</c>).</summary>
    CurrentUserDto? User { get; }

    /// <summary>True for an administrator: the bar under the menu has the settings menu (<c>_AdminMenu.cshtml:17</c>).</summary>
    bool IsAdministrator { get; }

    /// <summary>Told when the signed-in user changes.</summary>
    event Action? UserChanged;

    /// <summary>
    /// Learns who is signed in, then what the page at <paramref name="path"/> says to them: null to show it, else the address to go
    /// to in its place (sign-in with the return URL, or access denied).
    /// </summary>
    Task<string?> AuthorizeAsync(string path, CancellationToken cancellationToken);

    /// <summary>Log Off: signs out and goes home (<c>UserController.SignOut</c>).</summary>
    Task SignOutAsync(CancellationToken cancellationToken);
}

public sealed class LayoutViewModel(
    TicketDeskSettings settings,
    TimeProvider time,
    ICurrentUserService currentUser,
    IAuthServiceDelegate auth,
    NavigationManager navigation) : ILayoutViewModel
{
    /// <summary>Whether registration is on, asked of the API once, at the first page (roadmap item P-006).</summary>
    private Task<bool>? _registerEnabled;

    public const string AccountMenu = "account";
    public const string SettingsMenu = "settings";
    public const string LanguageMenu = "language";
    public const string AdminMenu = "admin";

    public const string HomeEntry = "home";
    public const string TicketCenterEntry = "ticket-center";
    public const string NewTicketEntry = "new-ticket";
    public const string AboutEntry = "about";

    private string? _open;

    public bool HomeEnabled => settings.HomeEnabled;

    public bool RegisterEnabled { get; private set; }

    public IReadOnlyList<KeyValuePair<string, string>> Cultures => CultureHelper.Cultures;

    public int Year => time.GetLocalNow().Year;

    public bool Expanded { get; private set; }

    public bool IsOpen(string menu) => _open == menu;

    public void Toggle(string menu) => _open = IsOpen(menu) ? null : menu;

    public void ToggleExpanded() => Expanded = !Expanded;

    public void CloseAll()
    {
        _open = null;
        Expanded = false;
    }

    public void CloseMenus() => _open = null;

    /// <summary>
    /// The original's <c>IsActiveRoute(action, controller)</c>: an entry is active on the addresses its action answers,
    /// matched as MVC matches a route, whatever the case, a trailing slash, a query or a fragment.
    /// </summary>
    public bool IsActive(string entry, string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        var segments = path.Split('?', '#')[0].ToUpperInvariant().Split('/', StringSplitOptions.RemoveEmptyEntries);
        return entry switch
        {
            // HomeController.Index: [Route("")] and [Route("index")].
            HomeEntry => segments is [] or ["INDEX"],

            // HomeController.About: [Route("about")].
            AboutEntry => segments is ["ABOUT"],

            // TicketController.New: [Route("new")] under the prefix "ticket".
            NewTicketEntry => segments is ["TICKET", "NEW"],

            // TicketCenterController.Index: [Route("{listName?}/{page:int?}")] under the prefix "tickets", apart from the
            // addresses its other actions answer.
            TicketCenterEntry => segments switch
            {
                ["TICKETS"] => true,
                ["TICKETS", var list] => !s_ticketCenterOtherActions.Contains(list),
                ["TICKETS", var list, var page] => !s_ticketCenterOtherActions.Contains(list)
                    && int.TryParse(page, NumberStyles.Integer, CultureInfo.InvariantCulture, out _),
                _ => false,
            },
            _ => false,
        };
    }

    public CurrentUserDto? User => currentUser.User;

    public bool IsAdministrator => User?.Roles.Contains(TicketDeskRoles.Administrators) ?? false;

    public event Action? UserChanged
    {
        add => currentUser.Changed += value;
        remove => currentUser.Changed -= value;
    }

    public async Task<string?> AuthorizeAsync(string path, CancellationToken cancellationToken)
    {
        await currentUser.EnsureLoadedAsync(cancellationToken);
        RegisterEnabled = await (_registerEnabled ??= auth.IsRegisterEnabledAsync(cancellationToken));
        return PageAuthorization.Decide(path, User) switch
        {
            PageAccess.SignIn => PageAuthorization.SignInAddress(path),
            PageAccess.AccessDenied => "/access-denied",
            _ => null,
        };
    }

    public async Task SignOutAsync(CancellationToken cancellationToken)
    {
        CloseAll();
        await currentUser.SignOutAsync(cancellationToken);
        navigation.NavigateTo("/");
    }

    /// <summary>The first segments of the ticket center's other actions (<c>TicketCenterController.cs:34, 56, 63, 84</c>).</summary>
    private static readonly string[] s_ticketCenterOtherActions = ["RESET-USER-LISTS", "PAGELIST", "FILTERLIST", "SORTLIST"];
}
