using Deskizr.Contracts.Tickets;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>
/// The search page (roadmap item P-016; the original's <c>SearchController.Index</c> and <c>Views/Search/Index.cshtml</c>): the term of
/// the address searched, nothing without one. A failure of the API shows the error page, as the original's failing action does.
/// </summary>
public interface ISearchViewModel
{
    /// <summary>What the search found, or null before it came and without a term.</summary>
    SearchResultsDto? Results { get; }

    /// <summary>Searches the term; nothing without one.</summary>
    Task LoadAsync(string? term, CancellationToken cancellationToken);

    /// <summary>A click on a result's panel: its ticket opened (<c>Scripts/ticketdesk/search.js</c>, the panel clickable to its link).</summary>
    void OpenTicket(int ticketId);
}
