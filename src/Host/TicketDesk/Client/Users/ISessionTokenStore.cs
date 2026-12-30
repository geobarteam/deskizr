using Deskizr.Contracts.Users;

namespace Deskizr.Host.TicketDesk.Client.Users;

/// <summary>
/// The session token the API returns at sign-in, kept in the browser's storage (<c>wwwroot/js/session.js</c>) with its expiry, and
/// sent by the cookie handler as the bearer value for a browser that drops the API's third-party cookie (architecture rule, Session).
/// </summary>
public interface ISessionTokenStore
{
    /// <summary>The token while it has not expired, else null.</summary>
    string? Token { get; }

    Task LoadAsync();

    Task SaveAsync(SessionDto session);

    Task ClearAsync();
}
