using Deskizr.Contracts.Users;

namespace Deskizr.Host.TicketDesk.Client.Users;

/// <summary>
/// The role lists of the original's <c>TdAuthorize</c> attributes, by the first segment of the page's address (the controllers'
/// route prefixes), and what they say to a visitor (<c>Infrastructure/Filters/TdAuthorizeAttribute.cs</c>): an anonymous visitor goes
/// to sign-in, a signed-in user without the role to access denied. Pages of no prefix here are public.
/// </summary>
public static class PageAuthorization
{
    private static readonly Dictionary<string, string> s_policies = new(StringComparer.OrdinalIgnoreCase)
    {
        ["account"] = TicketDeskPolicies.SignedIn,
        ["tickets"] = TicketDeskPolicies.TicketUsers,
        ["ticket"] = TicketDeskPolicies.TicketUsers,
        ["ticket-activity"] = TicketDeskPolicies.TicketUsers,
        ["search"] = TicketDeskPolicies.TicketUsers,
        ["file"] = TicketDeskPolicies.TicketUsers,
        ["auto-complete"] = TicketDeskPolicies.TicketUsers,
        ["admin"] = TicketDeskPolicies.Administrators,
    };

    /// <param name="path">The page's address relative to the base, query and fragment included.</param>
    /// <param name="user">The signed-in user, or null.</param>
    public static PageAccess Decide(string path, CurrentUserDto? user)
    {
        ArgumentNullException.ThrowIfNull(path);
        var first = path.Split('?', '#')[0].Split('/', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        if (first is null || !s_policies.TryGetValue(first, out var policy))
        {
            return PageAccess.Allowed;
        }

        if (user is null)
        {
            return PageAccess.SignIn;
        }

        return TicketDeskPolicies.Allows(policy, user.Roles) ? PageAccess.Allowed : PageAccess.AccessDenied;
    }

    /// <summary>The sign-in page's address with <paramref name="path"/> as its return URL, as the original's cookie middleware writes it.</summary>
    public static string SignInAddress(string path) => $"/user/sign-in?ReturnUrl={Uri.EscapeDataString("/" + path)}";

    /// <summary>
    /// ASP.NET Core's <c>Url.IsLocalUrl</c>, stricter than MVC's: an address of this application, starting with one <c>/</c>, or with
    /// <c>~/</c>, not followed by another <c>/</c> or a <c>\</c>, and without a control character.
    /// </summary>
    public static bool IsLocalUrl(string? url)
    {
        var path = url is ['~', '/', ..] ? url[1..] : url;
        return path is ['/'] or ['/', not ('/' or '\\'), ..] && !path.Any(char.IsControl);
    }
}
