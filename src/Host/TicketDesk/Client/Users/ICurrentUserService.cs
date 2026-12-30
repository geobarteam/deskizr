using Deskizr.Contracts.Users;

namespace Deskizr.Host.TicketDesk.Client.Users;

/// <summary>
/// Who is signed in, as the API says (<c>GET /api/auth/me</c>; anonymous when the call fails), for the layout and the pages' role
/// lists; told when it changes (a sign-in, a sign-out).
/// </summary>
public interface ICurrentUserService
{
    /// <summary>The signed-in user, or null for an anonymous visitor.</summary>
    CurrentUserDto? User { get; }

    event Action? Changed;

    /// <summary>Asks the API once, at the first page.</summary>
    Task EnsureLoadedAsync(CancellationToken cancellationToken);

    /// <summary>Keeps the new session and asks the API who it is.</summary>
    Task SignedInAsync(SessionDto session, CancellationToken cancellationToken);

    /// <summary>Ends the session on the API and in the browser.</summary>
    Task SignOutAsync(CancellationToken cancellationToken);

    /// <summary>Asks the API again who is signed in, after the user's name changed.</summary>
    Task RefreshAsync(CancellationToken cancellationToken);
}
