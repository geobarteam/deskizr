using System.Globalization;
using Deskizr.Contracts.Localization;
using Deskizr.Contracts.Localization.Views.Shared;
using Deskizr.Contracts.Users;
using Deskizr.Host.TicketDesk.Client.Users;
using Digiverse.DesignSystem.Components;
using Microsoft.AspNetCore.Components;
using MudBlazor;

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

    public const string LanguageMenu = "language";

    public const string HomeEntry = "home";
    public const string TicketCenterEntry = "ticket-center";
    public const string NewTicketEntry = "new-ticket";
    public const string AboutEntry = "about";

    private string? _open;

    /// <summary>The settings group, made once: the shell knows by it whether the user opened the group.</summary>
    private DvNavItem? _settingsGroup;

    private bool _known;
    private Action? _becameKnown;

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
    public static bool IsActive(string entry, string path)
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

    /// <summary>
    /// The shell marks an entry by its address alone, so what <see cref="IsActive"/> says is put into the entry: the ticket center is
    /// matched with the addresses under it only where it answers them, and Home, which has two addresses, stands on the second one with
    /// that address.
    /// </summary>
    public IReadOnlyList<DvNavItem> NavigationEntries(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        List<DvNavItem> entries = [];
        if (settings.HomeEnabled)
        {
            var atSecondAddress = path.StartsWith("index", StringComparison.OrdinalIgnoreCase) && IsActive(HomeEntry, path);
            entries.Add(Entry(_Layout.Home, atSecondAddress ? "/index" : "/", Icons.Material.Outlined.Home));
        }

        entries.Add(Entry(_Layout.TicketCenter, "/tickets", Icons.Material.Outlined.ConfirmationNumber, IsActive(TicketCenterEntry, path) ? DvNavMatch.Prefix : DvNavMatch.Exact));
        entries.Add(Entry(_Layout.NewTicket, "/ticket/new", Icons.Material.Outlined.Add));
        if (IsAdministrator)
        {
            entries.Add(_settingsGroup ??= SettingsGroup());
        }

        entries.Add(Entry(_Layout.About, "/about", Icons.Material.Outlined.Info));
        return entries;
    }

    public CurrentUserDto? User => currentUser.User;

    public bool IsAdministrator => User?.Roles.Contains(TicketDeskRoles.Administrators) ?? false;

    public bool IsVisitor => _known && User is null;

    public event Action? UserChanged
    {
        add
        {
            currentUser.Changed += value;
            _becameKnown += value;
        }

        remove
        {
            currentUser.Changed -= value;
            _becameKnown -= value;
        }
    }

    public async Task<string?> AuthorizeAsync(string path, CancellationToken cancellationToken)
    {
        await currentUser.EnsureLoadedAsync(cancellationToken);
        RegisterEnabled = await (_registerEnabled ??= auth.IsRegisterEnabledAsync(cancellationToken));
        if (!_known)
        {
            _known = true;
            _becameKnown?.Invoke();
        }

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

    private static DvNavItem Entry(string text, string address, string icon, DvNavMatch match = DvNavMatch.Exact) =>
        new() { Text = text, Href = address, Icon = icon, Match = match };

    /// <summary>The six settings pages (<c>_AdminMenuItems.cshtml</c>), each with the addresses under it, such as a page of the users' list.</summary>
    private static DvNavItem SettingsGroup() => new()
    {
        Text = _Layout.Settings,
        Icon = Icons.Material.Outlined.Settings,
        Children =
        [
            SettingsEntry(_Layout.ManageUsers, "/admin/users"),
            SettingsEntry(_Layout.ManageProjects, "/admin/projects"),
            SettingsEntry(_Layout.ApplicationSettings, "/admin/application-settings"),
            SettingsEntry(_Layout.PushNotificationSettings, "/admin/push-notification-settings"),
            SettingsEntry(_Layout.DemoDataManagement, "/admin/data-management/demo"),
            SettingsEntry(_Layout.SearchManagement, "/admin/search-manager"),
        ],
    };

    private static DvNavItem SettingsEntry(string text, string address) => new() { Text = text, Href = address, Match = DvNavMatch.Prefix };

    /// <summary>The first segments of the ticket center's other actions (<c>TicketCenterController.cs:34, 56, 63, 84</c>).</summary>
    private static readonly string[] s_ticketCenterOtherActions = ["RESET-USER-LISTS", "PAGELIST", "FILTERLIST", "SORTLIST"];
}
