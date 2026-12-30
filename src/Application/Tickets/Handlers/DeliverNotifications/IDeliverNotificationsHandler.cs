using Deskizr.Application.Shared.Domain;
using Deskizr.Contracts.Tickets;
using LanguageExt;

namespace Deskizr.Application.Tickets.Handlers.DeliverNotifications;

/// <summary>One round of the delivery of the queued notifications (roadmap item P-022).</summary>
public interface IDeliverNotificationsHandler
{
    Task<Either<Error, DeliveryRoundDto>> Handle(Contracts.Tickets.DeliverNotifications command, CancellationToken cancellationToken);
}
