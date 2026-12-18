using Deskizr.Contracts.Tickets;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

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
