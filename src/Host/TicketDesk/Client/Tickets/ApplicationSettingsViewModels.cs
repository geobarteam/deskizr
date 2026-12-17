using System.Globalization;
using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client.Shared.Services;
using Microsoft.JSInterop;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>The application settings' calls to the API (roadmap item P-019), answering a result in place of an exception.</summary>
public interface IApplicationSettingsServiceDelegate
{
    Task<ServiceResult<ApplicationSettingsDto>> GetAsync(CancellationToken cancellationToken);

    Task<ServiceResult<ApplicationSettingsDto>> UpdateAsync(ApplicationSettingsForm settings, CancellationToken cancellationToken);
}

public sealed class ApplicationSettingsServiceDelegate(IApplicationSettingsApi api) : IApplicationSettingsServiceDelegate
{
    public Task<ServiceResult<ApplicationSettingsDto>> GetAsync(CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.GetAsync(cancellationToken));

    public Task<ServiceResult<ApplicationSettingsDto>> UpdateAsync(ApplicationSettingsForm settings, CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.UpdateAsync(settings, cancellationToken));
}

/// <summary>What the select2 lists hold: the three select lists and the names of the default new user roles, each in its order.</summary>
public sealed record ApplicationSettingsLists(string[] TicketTypes, string[] Categories, string[] Priorities, string[] DefaultRoles);

/// <summary>
/// The settings page's lists in the browser (DEV-27): the original's <c>Scripts/ticketdesk/application-settings.js</c> kept through
/// JavaScript interop (<c>wwwroot/js/application-settings.js</c>): select2 on the three lists, as free tags in their order, and on the
/// default roles, Pending Approval locked.
/// </summary>
public interface IApplicationSettingsEditor
{
    /// <summary>Starts, or starts again, the lists on these values and these roles.</summary>
    Task StartAsync(ApplicationSettingsLists lists, IReadOnlyList<RoleOptionDto> roles);

    Task<ApplicationSettingsLists> ReadAsync();

    Task StopAsync();
}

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

/// <summary>
/// The application settings page (the original's <c>ApplicationSettingsController.Index</c> and <c>Views/ApplicationSettings/Index.cshtml</c>):
/// the stored settings, the lists started on them once the page shows them; the save sends the form with what the lists hold and shows
/// the page again with what was saved. Settings the API cannot give or save show the error page, as the original's failing action does.
/// </summary>
public interface IApplicationSettingsViewModel
{
    ApplicationSettingsForm Model { get; }

    Task LoadAsync();

    /// <summary>Starts the lists after a render that shows new values; nothing otherwise.</summary>
    Task ShowListsAsync();

    Task SubmitAsync();

    Task StopAsync();
}

public sealed class ApplicationSettingsViewModel(IApplicationSettingsServiceDelegate settings, IApplicationSettingsEditor editor) : IApplicationSettingsViewModel
{
    private ApplicationSettingsDto? _page;

    private bool _listsPending;

    public ApplicationSettingsForm Model { get; private set; } = new();

    public async Task LoadAsync() => Show(Done(await settings.GetAsync(CancellationToken.None)));

    public async Task ShowListsAsync()
    {
        if (!_listsPending || _page is null)
        {
            return;
        }

        _listsPending = false;
        var stored = _page.Settings;
        await editor.StartAsync(new ApplicationSettingsLists(stored.TicketTypes, stored.Categories, stored.Priorities, stored.DefaultRoles), _page.Roles);
    }

    public async Task SubmitAsync()
    {
        var lists = await editor.ReadAsync();
        var form = Model with { TicketTypes = lists.TicketTypes, Categories = lists.Categories, Priorities = lists.Priorities, DefaultRoles = lists.DefaultRoles };
        Show(Done(await settings.UpdateAsync(form, CancellationToken.None)));
    }

    public Task StopAsync() => editor.StopAsync();

    private void Show(ApplicationSettingsDto shown)
    {
        _page = shown;
        Model = shown.Settings with { };
        _listsPending = true;
    }

    private static ApplicationSettingsDto Done(ServiceResult<ApplicationSettingsDto> result) =>
        result.Error is { } error ? throw new InvalidOperationException(error) : result.Value!;
}
