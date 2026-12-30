using System.Globalization;
using Deskizr.Contracts.Tickets;
using Microsoft.JSInterop;

namespace Deskizr.Host.TicketDesk.Client.Users;

public sealed class UserRolesEditor(IJSRuntime js) : IUserRolesEditor, IAsyncDisposable, IDisposable
{
    private IJSObjectReference? _module;

    /// <summary>A container disposed synchronously holds no module to release: the browser's runtime keeps none past the page.</summary>
    public void Dispose() => _module = null;

    public async Task StartAsync(IReadOnlyList<RoleOptionDto> roles, IReadOnlyList<string> selected, string pendingRole)
    {
        _module ??= await js.InvokeAsync<IJSObjectReference>("import", "./js/admin-edit-user.js");
        await _module.InvokeVoidAsync("start", roles, selected, pendingRole, CultureInfo.CurrentUICulture.Name);
    }

    public async Task<string[]> ReadAsync() =>
        await (_module ?? throw new InvalidOperationException("The roles list is not started.")).InvokeAsync<string[]>("read");

    public async Task StopAsync()
    {
        if (_module is not null)
        {
            await _module.InvokeVoidAsync("stop");
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_module is not null)
        {
            await _module.DisposeAsync();
            _module = null;
        }
    }
}
