using Deskizr.Contracts.Users;
using Digiverse.DesignSystem.Components;

namespace Deskizr.Host.TicketDesk.Client.Shared;

/// <summary>
/// What the frame and the shared layout show, and which of the old menus is open (the original's <c>Views/Shared/_Layout.cshtml</c> and
/// its partials): the navigation's entries for the current user, the register link when registration is on (the API's setting, as it is
/// the original's server's), the languages, and the year of the footer.
/// </summary>
public interface ILayoutViewModel
{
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

    /// <summary>The signed-in user, or null for an anonymous visitor (the original's <c>User.Identity</c>).</summary>
    CurrentUserDto? User { get; }

    /// <summary>True once the API said that nobody is signed in: Sign In is offered, and Register when registration is on.</summary>
    bool IsVisitor { get; }

    /// <summary>
    /// The navigation's entries for the current user at <paramref name="path"/>, the address relative to the base: Settings for an
    /// administrator only (DEV-56), and the entry of the current page the one the shell marks.
    /// </summary>
    IReadOnlyList<DvNavItem> NavigationEntries(string path);

    /// <summary>Told when the signed-in user changes, and once it is known who is signed in and whether registration is on.</summary>
    event Action? UserChanged;

    /// <summary>
    /// Learns who is signed in, then what the page at <paramref name="path"/> says to them: null to show it, else the address to go
    /// to in its place (sign-in with the return URL, or access denied).
    /// </summary>
    Task<string?> AuthorizeAsync(string path, CancellationToken cancellationToken);

    /// <summary>Log Off: signs out and goes home (<c>UserController.SignOut</c>).</summary>
    Task SignOutAsync(CancellationToken cancellationToken);
}
