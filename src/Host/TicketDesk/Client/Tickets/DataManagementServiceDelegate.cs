using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client.Shared.Services;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

public sealed class DataManagementServiceDelegate(IDataManagementApi api) : IDataManagementServiceDelegate
{
    public Task<ServiceResult<bool>> RemoveDemoDataAsync(CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.RemoveDemoDataAsync(cancellationToken));

    public Task<ServiceResult<bool>> CreateDemoDataAsync(CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.CreateDemoDataAsync(cancellationToken));
}
