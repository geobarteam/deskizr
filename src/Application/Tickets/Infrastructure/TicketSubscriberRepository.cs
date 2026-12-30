using Deskizr.Application.Shared.Infrastructure;
using Deskizr.Application.Tickets.Domain;
using Microsoft.EntityFrameworkCore;

namespace Deskizr.Application.Tickets.Infrastructure;

/// <summary>The tickets' subscribers on the data store.</summary>
public sealed class TicketSubscriberRepository(DataStore store) : ITicketSubscriberRepository
{
    public Task<bool> TicketExistsAsync(int ticketId, CancellationToken cancellationToken) =>
        store.Set<Ticket>().AnyAsync(ticket => ticket.TicketId == ticketId, cancellationToken);

    /// <summary>The subscription with its notifications tracked, so that removing it removes them (P-014).</summary>
    public async Task<TicketSubscriber?> FindAsync(int ticketId, string subscriberId, CancellationToken cancellationToken)
    {
        await store.Set<TicketEventNotification>()
            .Where(notification => notification.TicketId == ticketId && notification.SubscriberId == subscriberId)
            .LoadAsync(cancellationToken);
        return await store.Set<TicketSubscriber>()
            .SingleOrDefaultAsync(subscriber => subscriber.TicketId == ticketId && subscriber.SubscriberId == subscriberId, cancellationToken);
    }

    public void Add(TicketSubscriber subscriber) => store.Add(subscriber);

    public void Remove(TicketSubscriber subscriber) => store.Remove(subscriber);
}
