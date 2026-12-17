using Deskizr.Application.Shared.Domain;
using LanguageExt;

namespace Deskizr.Application.Tickets.Handlers.PerformTicketActivity;

/// <summary>An activity's post on a ticket's page (roadmap item P-012).</summary>
public interface IPerformTicketActivityHandler
{
    /// <summary>The activity performed; not found for a ticket or an activity that does not exist, forbidden where the ticket and the role do not allow it.</summary>
    Task<Either<Error, Unit>> Handle(Contracts.Tickets.PerformTicketActivity command, CancellationToken cancellationToken);
}
