using System.Globalization;
using Deskizr.Contracts.Users;
using Microsoft.JSInterop;

namespace Deskizr.Host.TicketDesk.Client.Users;

public sealed class SessionTokenStore(IJSRuntime js, TimeProvider time) : ISessionTokenStore
{
    private const char Separator = ' ';
    private string? _token;
    private DateTimeOffset _expires;

    public string? Token => _token is not null && _expires > time.GetUtcNow() ? _token : null;

    public async Task LoadAsync()
    {
        var stored = await InvokeModuleAsync(module => module.InvokeAsync<string?>("load"));
        var parts = stored?.Split(Separator);
        if (parts is [var value, var expiry] && DateTimeOffset.TryParse(expiry, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var parsed))
        {
            _token = value;
            _expires = parsed;
        }
    }

    public async Task SaveAsync(SessionDto session)
    {
        ArgumentNullException.ThrowIfNull(session);
        _token = session.Token;
        _expires = session.Expires;
        var value = string.Join(Separator, session.Token, session.Expires.ToString("O", CultureInfo.InvariantCulture));
        await InvokeModuleAsync(module => module.InvokeVoidAsync("save", value, session.Persistent));
    }

    public async Task ClearAsync()
    {
        _token = null;
        await InvokeModuleAsync(module => module.InvokeVoidAsync("clear"));
    }

    private async Task<T> InvokeModuleAsync<T>(Func<IJSObjectReference, ValueTask<T>> call)
    {
        await using var module = await js.InvokeAsync<IJSObjectReference>("import", "./js/session.js");
        return await call(module);
    }

    private async Task InvokeModuleAsync(Func<IJSObjectReference, ValueTask> call)
    {
        await using var module = await js.InvokeAsync<IJSObjectReference>("import", "./js/session.js");
        await call(module);
    }
}
