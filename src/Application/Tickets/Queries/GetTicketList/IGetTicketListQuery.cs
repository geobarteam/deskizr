using Deskizr.Application.Shared.Domain;
using Deskizr.Contracts.Tickets;
using LanguageExt;

namespace Deskizr.Application.Tickets.Queries.GetTicketList;

/// <summary>One page of one of the signed-in user's ticket lists (roadmap item P-008).</summary>
public interface IGetTicketListQuery
{
    /// <summary>The list; not found for a list the user has not, invalid for a page below 1.</summary>
    Task<Either<Error, TicketListDto>> Execute(Contracts.Tickets.GetTicketList query, CancellationToken cancellationToken);
}
