using Deskizr.Application.Shared.Domain;
using LanguageExt;

namespace Deskizr.Application.Tickets.Handlers.QueueTicketNotifications;

/// <summary>The notification queue filled with the events one save added (roadmap item P-021).</summary>
public interface IQueueTicketNotificationsHandler
{
    Task<Either<Error, Unit>> Handle(Contracts.Tickets.QueueTicketNotifications command, CancellationToken cancellationToken);
}
