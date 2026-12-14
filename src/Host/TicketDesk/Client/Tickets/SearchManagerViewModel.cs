using Deskizr.Contracts.Tickets;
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

public sealed class SearchManagerServiceDelegate(ISearchManagerApi api) : ISearchManagerServiceDelegate
{
    public Task<ServiceResult<bool>> RemoveIndexAsync(CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.RemoveIndexAsync(cancellationToken));

    public Task<ServiceResult<bool>> PopulateIndexAsync(CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.PopulateIndexAsync(cancellationToken));
}

/// <summary>
/// The search manager page (roadmap item P-017; the original's <c>SearchManagerController</c> and <c>Views/SearchManager/Index.cshtml</c>):
/// each action asked of the API, then its outcome alone, as the original renders the page again for each action. A failure of the API
/// shows the error page, as the original's failing action does.
/// </summary>
public interface ISearchManagerViewModel
{
    /// <summary>The index was removed by the last action: "Removed".</summary>
    bool IndexRemoved { get; }

    /// <summary>The index was populated by the last action: "Populated".</summary>
    bool IndexPopulated { get; }

    Task RemoveIndexAsync();

    Task PopulateIndexAsync();
}

public sealed class SearchManagerViewModel(ISearchManagerServiceDelegate manager) : ISearchManagerViewModel
{
    public bool IndexRemoved { get; private set; }

    public bool IndexPopulated { get; private set; }

    public async Task RemoveIndexAsync()
    {
        IndexRemoved = IndexPopulated = false;
        Done(await manager.RemoveIndexAsync(CancellationToken.None));
        IndexRemoved = true;
    }

    public async Task PopulateIndexAsync()
    {
        IndexRemoved = IndexPopulated = false;
        Done(await manager.PopulateIndexAsync(CancellationToken.None));
        IndexPopulated = true;
    }

    private static void Done(ServiceResult<bool> result)
    {
        if (result.Error is not null)
        {
            throw new InvalidOperationException(result.Error);
        }
    }
}
