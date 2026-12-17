namespace Deskizr.Host.TicketDesk.Client.Users;

/// <summary>What a page's role list says to its visitor.</summary>
public enum PageAccess
{
    Allowed,

    /// <summary>An anonymous visitor of a protected page: sign-in, with the page as the return URL.</summary>
    SignIn,

    /// <summary>A signed-in user without the role: access denied.</summary>
    AccessDenied,
}
