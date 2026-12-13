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
}

public sealed class SearchViewModel(ISearchServiceDelegate search) : ISearchViewModel
{
    public SearchResultsDto? Results { get; private set; }

    public async Task LoadAsync(string? term, CancellationToken cancellationToken)
    {
        Results = null;
        if (string.IsNullOrEmpty(term))
        {
            return;
        }

        var found = await search.SearchAsync(term, cancellationToken);
        Results = found.Error is null ? found.Value : throw new InvalidOperationException(found.Error);
    }
}
