using Deskizr.Contracts.Tickets;

namespace Deskizr.Host.TicketDesk.Client.Users;

/// <summary>
/// The roles list on a user's page in the browser (DEV-27): the original's <c>Scripts/ticketdesk/admin-edit-user.js</c> kept through
/// JavaScript interop (<c>wwwroot/js/admin-edit-user.js</c>): select2 on the roles, Pending Approval taken out when another is chosen.
/// </summary>
public interface IUserRolesEditor
{
    Task StartAsync(IReadOnlyList<RoleOptionDto> roles, IReadOnlyList<string> selected, string pendingRole);

    Task<string[]> ReadAsync();

    Task StopAsync();
}
