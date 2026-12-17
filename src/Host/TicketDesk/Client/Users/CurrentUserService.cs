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

public sealed class CurrentUserService(IAuthServiceDelegate auth, ISessionTokenStore tokens) : ICurrentUserService
{
    private Task? _loading;

    public CurrentUserDto? User { get; private set; }

    public event Action? Changed;

    public Task EnsureLoadedAsync(CancellationToken cancellationToken) => _loading ??= LoadAsync(cancellationToken);

    public async Task SignedInAsync(SessionDto session, CancellationToken cancellationToken)
    {
        await tokens.SaveAsync(session);
        _loading = LoadAsync(cancellationToken);
        await _loading;
    }

    public async Task SignOutAsync(CancellationToken cancellationToken)
    {
        await auth.SignOutAsync(cancellationToken);
        await tokens.ClearAsync();
        User = null;
        Changed?.Invoke();
    }

    public async Task RefreshAsync(CancellationToken cancellationToken)
    {
        _loading = LoadAsync(cancellationToken);
        await _loading;
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        User = await auth.GetCurrentUserAsync(cancellationToken);
        Changed?.Invoke();
    }
}
