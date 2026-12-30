using Deskizr.Contracts.Home;
using Deskizr.Host.TicketDesk.Client.Shared.Services;

namespace Deskizr.Host.TicketDesk.Client.Home;

public sealed class HomeServiceDelegate(IHomeApi api) : IHomeServiceDelegate
{
    public Task<ServiceResult<HostingDto>> GetHostingAsync(CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.GetHostingAsync(cancellationToken));
}
