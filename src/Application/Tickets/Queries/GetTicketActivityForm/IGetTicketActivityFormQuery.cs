using Deskizr.Application.Shared.Domain;
using Deskizr.Contracts.Tickets;
using LanguageExt;

namespace Deskizr.Application.Tickets.Queries.GetTicketActivityForm;

/// <summary>The form of an activity on a ticket's page (roadmap item P-012).</summary>
public interface IGetTicketActivityFormQuery
{
    /// <summary>The form; not found for a ticket or an activity that does not exist.</summary>
    Task<Either<Error, TicketActivityFormDto>> Execute(Contracts.Tickets.GetTicketActivityForm query, CancellationToken cancellationToken);
}
