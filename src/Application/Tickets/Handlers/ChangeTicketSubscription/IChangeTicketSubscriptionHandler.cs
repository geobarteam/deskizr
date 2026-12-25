using Deskizr.Application.Shared.Domain;
using Deskizr.Contracts.Tickets;
using LanguageExt;

namespace Deskizr.Application.Tickets.Handlers.ChangeTicketSubscription;

/// <summary>The watch button of a ticket's page (roadmap item P-010).</summary>
public interface IChangeTicketSubscriptionHandler
{
    /// <summary>Whether the user watches the ticket afterwards; not found for a ticket that does not exist.</summary>
    Task<Either<Error, TicketSubscriptionDto>> Handle(Contracts.Tickets.ChangeTicketSubscription command, CancellationToken cancellationToken);
}
