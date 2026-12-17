using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Domain;
using Deskizr.Contracts.Tickets;
using LanguageExt;

namespace Deskizr.Application.Tickets.Handlers.ChangeTicketSubscription;

/// <summary>The watch button of a ticket's page (roadmap item P-010).</summary>
public interface IChangeTicketSubscriptionHandler
{
    /// <summary>Whether the user watches the ticket afterwards; not found for a ticket that does not exist.</summary>
    Task<Either<Error, TicketSubscriptionDto>> Handle(Contracts.Tickets.ChangeTicketSubscription command, CancellationToken cancellationToken);
}

/// <summary>
/// The original's <c>TicketController.ChangeTicketSubscription</c> (<c>TicketDesk.Web.Client/Controllers/TicketController.cs:145-169</c>):
/// a user who does not watch the ticket starts to, one who does stops.
/// </summary>
public sealed class ChangeTicketSubscriptionHandler(ITicketSubscriberRepository subscribers, IUnitOfWork unitOfWork) : IChangeTicketSubscriptionHandler
{
    public async Task<Either<Error, TicketSubscriptionDto>> Handle(Contracts.Tickets.ChangeTicketSubscription command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (!await subscribers.TicketExistsAsync(command.TicketId, cancellationToken))
        {
            return Error.NotFound($"No ticket {command.TicketId}.");
        }

        var subscriber = await subscribers.FindAsync(command.TicketId, command.UserId, cancellationToken);
        if (subscriber is null)
        {
            subscribers.Add(new TicketSubscriber { TicketId = command.TicketId, SubscriberId = command.UserId });
        }
        else
        {
            subscribers.Remove(subscriber);
        }

        await unitOfWork.SaveAsync(cancellationToken);
        return new TicketSubscriptionDto(subscriber is null);
    }
}
