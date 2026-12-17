using System.Globalization;
using Deskizr.Application.Tickets.Domain;
using Deskizr.Contracts.Tickets;

namespace Deskizr.Application.Tickets.Infrastructure;

/// <summary>Each save's events, with the culture of the request that saved them.</summary>
public sealed class SavedEventsChannelGateway(SavedEventsChannel queue) : INotificationQueueGateway
{
    public void Enqueue(IReadOnlyCollection<int> eventIds, IReadOnlyCollection<int> newTicketEventIds) =>
        queue.Add(new QueueTicketNotifications([.. eventIds], [.. newTicketEventIds], CultureInfo.CurrentUICulture.Name));
}
