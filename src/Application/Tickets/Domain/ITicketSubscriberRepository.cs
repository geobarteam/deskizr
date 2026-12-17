namespace Deskizr.Application.Tickets.Domain;

/// <summary>A ticket's subscribers to change (roadmap item P-010).</summary>
public interface ITicketSubscriberRepository
{
    /// <summary>True when the ticket exists.</summary>
    Task<bool> TicketExistsAsync(int ticketId, CancellationToken cancellationToken);

    /// <summary>The user's subscription to the ticket, or null.</summary>
    Task<TicketSubscriber?> FindAsync(int ticketId, string subscriberId, CancellationToken cancellationToken);

    void Add(TicketSubscriber subscriber);

    void Remove(TicketSubscriber subscriber);
}
