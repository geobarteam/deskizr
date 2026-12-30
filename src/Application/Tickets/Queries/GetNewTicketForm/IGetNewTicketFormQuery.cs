using Deskizr.Application.Shared.Domain;
using Deskizr.Contracts.Tickets;
using LanguageExt;

namespace Deskizr.Application.Tickets.Queries.GetNewTicketForm;

/// <summary>The new ticket form of the signed-in ticket user (roadmap item P-011).</summary>
public interface IGetNewTicketFormQuery
{
    Task<Either<Error, NewTicketFormDto>> Execute(Contracts.Tickets.GetNewTicketForm query, CancellationToken cancellationToken);
}
