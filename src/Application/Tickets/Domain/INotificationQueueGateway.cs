namespace Deskizr.Application.Tickets.Domain;

/// <summary>The gateway to the queue of the events saved, which the API's hosted service takes into the notification queue (DEV-13).</summary>
public interface INotificationQueueGateway
{
    void Enqueue(IReadOnlyCollection<int> eventIds, IReadOnlyCollection<int> newTicketEventIds);
}
