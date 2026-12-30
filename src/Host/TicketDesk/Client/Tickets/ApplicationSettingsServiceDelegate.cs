using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client.Shared.Services;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

public sealed class ApplicationSettingsServiceDelegate(IApplicationSettingsApi api) : IApplicationSettingsServiceDelegate
{
    public Task<ServiceResult<ApplicationSettingsDto>> GetAsync(CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.GetAsync(cancellationToken));

    public Task<ServiceResult<ApplicationSettingsDto>> UpdateAsync(ApplicationSettingsForm settings, CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.UpdateAsync(settings, cancellationToken));
}
