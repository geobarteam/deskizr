namespace Deskizr.Host.TicketDesk.Client.Tickets;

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
