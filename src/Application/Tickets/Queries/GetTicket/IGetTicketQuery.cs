using Deskizr.Application.Shared.Domain;
using Deskizr.Contracts.Tickets;
using LanguageExt;

namespace Deskizr.Application.Tickets.Queries.GetTicket;

/// <summary>One ticket's page for the signed-in ticket user (roadmap item P-010).</summary>
public interface IGetTicketQuery
{
    /// <summary>The ticket; not found for a ticket that does not exist.</summary>
    Task<Either<Error, TicketDto>> Execute(Contracts.Tickets.GetTicket query, CancellationToken cancellationToken);
}
