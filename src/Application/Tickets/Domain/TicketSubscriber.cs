namespace Deskizr.Application.Tickets.Domain;

/// <summary>A user who watches a ticket (<c>dbo.TicketSubscribers</c>, <c>TicketDesk.Domain/Model/TicketSubscriber.cs</c>).</summary>
public sealed class TicketSubscriber
{
    public int TicketId { get; set; }

    public required string SubscriberId { get; init; }
}
