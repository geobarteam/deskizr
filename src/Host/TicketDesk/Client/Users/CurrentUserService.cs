using Deskizr.Contracts.Users;

namespace Deskizr.Host.TicketDesk.Client.Users;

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
