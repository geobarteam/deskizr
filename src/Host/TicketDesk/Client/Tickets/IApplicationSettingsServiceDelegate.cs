using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client.Shared.Services;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>The application settings' calls to the API (roadmap item P-019), answering a result in place of an exception.</summary>
public interface IApplicationSettingsServiceDelegate
{
    Task<ServiceResult<ApplicationSettingsDto>> GetAsync(CancellationToken cancellationToken);

    Task<ServiceResult<ApplicationSettingsDto>> UpdateAsync(ApplicationSettingsForm settings, CancellationToken cancellationToken);
}
