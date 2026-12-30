namespace Deskizr.Application.Tickets.Domain;

/// <summary>
/// An event's notification of one subscriber (<c>dbo.TicketEventNotifications</c>, <c>TicketDesk.Domain/Model/TicketEventNotification.cs</c>):
/// the new and read markers.
/// </summary>
public sealed class TicketEventNotification
{
    public int TicketId { get; set; }

    public int EventId { get; set; }

    public required string SubscriberId { get; init; }

    public bool IsNew { get; set; }

    public bool IsRead { get; set; }
}
