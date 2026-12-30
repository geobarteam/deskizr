using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client.Shared.Services;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

public sealed class NavigationServiceDelegate(INavigationApi api) : INavigationServiceDelegate
{
    public Task<ServiceResult<ProjectMenuDto>> GetProjectMenuAsync(CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.GetProjectMenuAsync(cancellationToken));

    public Task<ServiceResult<bool>> ChangeProjectAsync(ChangeProject command, CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.ChangeProjectAsync(command, cancellationToken));
}
