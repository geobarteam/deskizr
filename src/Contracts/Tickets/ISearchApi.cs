using Refit;

namespace Deskizr.Contracts.Tickets;

/// <summary>The search's API for the ticket users (roadmap item P-016): the route equals the controller's.</summary>
public interface ISearchApi
{
    /// <summary>The tickets found for the term in the user's selected project; none without a term.</summary>
    [Get("/api/search")]
    Task<SearchResultsDto> SearchAsync([Query] string? term, CancellationToken cancellationToken);
}
