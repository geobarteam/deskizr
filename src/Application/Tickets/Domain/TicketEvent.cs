namespace Deskizr.Application.Tickets.Domain;

/// <summary>An event of a ticket (<c>dbo.TicketEvents</c>, <c>TicketDesk.Domain/Model/TicketEvent.cs</c>).</summary>
public sealed class TicketEvent
{
    public int TicketId { get; set; }

    public int EventId { get; set; }

    public string? EventDescription { get; set; }

    public string? Comment { get; set; }

    public bool IsHtml { get; set; }

    public required string EventBy { get; set; }

    public DateTimeOffset EventDate { get; set; }

    public TicketActivity ForActivity { get; set; }

    public List<TicketEventNotification> TicketEventNotifications { get; } = [];

    /// <summary>
    /// One notification per subscriber of the ticket (roadmap item P-014, <c>TicketEvent.CreateSubscriberEventNotifications</c>): new and
    /// unread for every subscriber but the user who wrote the event, read and not new for that user.
    /// </summary>
    public void CreateSubscriberEventNotifications(IEnumerable<TicketSubscriber> subscribers)
    {
        ArgumentNullException.ThrowIfNull(subscribers);
        foreach (var subscriber in subscribers)
        {
            var isSubscriberEvent = EventBy == subscriber.SubscriberId;
            TicketEventNotifications.Add(new TicketEventNotification
            {
                TicketId = TicketId,
                SubscriberId = subscriber.SubscriberId,
                IsNew = !isSubscriberEvent,
                IsRead = isSubscriberEvent,
            });
        }
    }
}
