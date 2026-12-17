using System.Globalization;
using Deskizr.Contracts.Users;
using Microsoft.JSInterop;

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

public sealed class SessionTokenStore(IJSRuntime js, TimeProvider time) : ISessionTokenStore
{
    private const char Separator = ' ';
    private string? _token;
    private DateTimeOffset _expires;

    public string? Token => _token is not null && _expires > time.GetUtcNow() ? _token : null;

    public async Task LoadAsync()
    {
        var stored = await Module(module => module.InvokeAsync<string?>("load"));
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
        await Module(module => module.InvokeVoidAsync("save", value, session.Persistent));
    }

    public async Task ClearAsync()
    {
        _token = null;
        await Module(module => module.InvokeVoidAsync("clear"));
    }

    private async Task<T> Module<T>(Func<IJSObjectReference, ValueTask<T>> call)
    {
        await using var module = await js.InvokeAsync<IJSObjectReference>("import", "./js/session.js");
        return await call(module);
    }

    private async Task Module(Func<IJSObjectReference, ValueTask> call)
    {
        await using var module = await js.InvokeAsync<IJSObjectReference>("import", "./js/session.js");
        await call(module);
    }
}
