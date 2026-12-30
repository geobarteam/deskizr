using Deskizr.Host.TicketDesk.Client.Shared.Services;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>The search index management's calls to the API (roadmap item P-017), answering a result in place of an exception.</summary>
public interface ISearchManagerServiceDelegate
{
    /// <summary>The index removed.</summary>
    Task<ServiceResult<bool>> RemoveIndexAsync(CancellationToken cancellationToken);

    /// <summary>The index rebuilt from every ticket.</summary>
    Task<ServiceResult<bool>> PopulateIndexAsync(CancellationToken cancellationToken);
}
