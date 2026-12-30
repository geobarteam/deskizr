using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client.Shared.Services;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

public sealed class SearchServiceDelegate(ISearchApi api) : ISearchServiceDelegate
{
    public Task<ServiceResult<SearchResultsDto>> SearchAsync(string term, CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.SearchAsync(term, cancellationToken));
}
