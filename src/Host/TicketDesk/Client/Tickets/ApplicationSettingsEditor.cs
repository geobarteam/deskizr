using System.Globalization;
using Deskizr.Contracts.Tickets;
using Microsoft.JSInterop;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

public sealed class ApplicationSettingsEditor(IJSRuntime js) : IApplicationSettingsEditor, IAsyncDisposable, IDisposable
{
    private IJSObjectReference? _module;

    /// <summary>A container disposed synchronously holds no module to release: the browser's runtime keeps none past the page.</summary>
    public void Dispose() => _module = null;

    public async Task StartAsync(ApplicationSettingsLists lists, IReadOnlyList<RoleOptionDto> roles)
    {
        _module ??= await js.InvokeAsync<IJSObjectReference>("import", "./js/application-settings.js");
        await _module.InvokeVoidAsync("start", lists, roles, CultureInfo.CurrentUICulture.Name);
    }

    public async Task<ApplicationSettingsLists> ReadAsync() =>
        await (_module ?? throw new InvalidOperationException("The lists are not started.")).InvokeAsync<ApplicationSettingsLists>("read");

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
