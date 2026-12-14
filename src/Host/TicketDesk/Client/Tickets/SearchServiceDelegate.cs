using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client.Shared.Services;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>The search's call to the API (roadmap item P-016), answering a result in place of an exception.</summary>
public interface ISearchServiceDelegate
{
    /// <summary>The tickets found for the term in the user's selected project.</summary>
    Task<ServiceResult<SearchResultsDto>> SearchAsync(string term, CancellationToken cancellationToken);
}

public sealed class SearchServiceDelegate(ISearchApi api) : ISearchServiceDelegate
{
    public Task<ServiceResult<SearchResultsDto>> SearchAsync(string term, CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.SearchAsync(term, cancellationToken));
}
