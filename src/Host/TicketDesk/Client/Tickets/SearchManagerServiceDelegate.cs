using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client.Shared.Services;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

public sealed class SearchManagerServiceDelegate(ISearchManagerApi api) : ISearchManagerServiceDelegate
{
    public Task<ServiceResult<bool>> RemoveIndexAsync(CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.RemoveIndexAsync(cancellationToken));

    public Task<ServiceResult<bool>> PopulateIndexAsync(CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.PopulateIndexAsync(cancellationToken));
}
