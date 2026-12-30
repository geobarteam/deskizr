using Refit;

namespace Deskizr.Contracts.Tickets;

/// <summary>
/// The search index management's API for administrators (roadmap item P-017; the original's <c>SearchManagerController</c>), its actions
/// POSTs (DEV-7): the route equals the controller's.
/// </summary>
public interface ISearchManagerApi
{
    /// <summary>The index removed; 204.</summary>
    [Post("/api/admin/search-manager/remove-index")]
    Task RemoveIndexAsync(CancellationToken cancellationToken);

    /// <summary>The index rebuilt from every ticket; 204.</summary>
    [Post("/api/admin/search-manager/populate-index")]
    Task PopulateIndexAsync(CancellationToken cancellationToken);
}
