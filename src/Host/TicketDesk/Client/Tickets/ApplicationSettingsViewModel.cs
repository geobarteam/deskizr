using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client.Shared.Services;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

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
