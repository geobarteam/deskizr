using Deskizr.Application.Shared.Domain;
using Deskizr.Contracts.Tickets;
using LanguageExt;

namespace Deskizr.Application.Tickets.Queries.SearchTickets;

/// <summary>The signed-in user's search (roadmap item P-016).</summary>
public interface ISearchTicketsQuery
{
    /// <summary>The tickets found for the term in the user's selected project, best match first; none without a term.</summary>
    Task<Either<Error, SearchResultsDto>> Execute(Contracts.Tickets.SearchTickets query, CancellationToken cancellationToken);
}
