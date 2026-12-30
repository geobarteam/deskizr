using Deskizr.Contracts.Users;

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
