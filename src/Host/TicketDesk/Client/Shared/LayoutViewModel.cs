using System.Globalization;
using Deskizr.Contracts.Localization;
using Deskizr.Contracts.Users;
using Deskizr.Host.TicketDesk.Client.Users;
using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Shared;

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
