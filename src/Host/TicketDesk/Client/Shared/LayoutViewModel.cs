using Deskizr.Contracts.Localization;

namespace Deskizr.Host.TicketDesk.Client.Shared;

/// <summary>
/// What the shared layout shows and which of its menus is open (the original's <c>Views/Shared/_Layout.cshtml</c> and its
/// partials, with Bootstrap's dropdown and collapse in place of its script): the home link when the home page is on, the
/// register link when registration is on, the languages, and the year of the footer.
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
}

public sealed class LayoutViewModel(TicketDeskSettings settings, TimeProvider time) : ILayoutViewModel
{
    public const string AccountMenu = "account";
    public const string SettingsMenu = "settings";
    public const string LanguageMenu = "language";

    public const string HomeEntry = "home";
    public const string TicketCenterEntry = "ticket-center";
    public const string NewTicketEntry = "new-ticket";
    public const string AboutEntry = "about";

    private string? open;

    public bool HomeEnabled => settings.HomeEnabled;

    public bool RegisterEnabled => settings.RegisterEnabled;

    public IReadOnlyList<KeyValuePair<string, string>> Cultures => CultureHelper.Cultures;

    public int Year => time.GetLocalNow().Year;

    public bool Expanded { get; private set; }

    public bool IsOpen(string menu) => open == menu;

    public void Toggle(string menu) => open = IsOpen(menu) ? null : menu;

    public void ToggleExpanded() => Expanded = !Expanded;

    public void CloseAll()
    {
        open = null;
        Expanded = false;
    }

    public void CloseMenus() => throw new NotImplementedException();

    public bool IsActive(string entry, string path) => throw new NotImplementedException();
}
