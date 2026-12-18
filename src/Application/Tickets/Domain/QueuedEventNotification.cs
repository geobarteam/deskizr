namespace Deskizr.Application.Tickets.Domain;

/// <summary>An event's notification of one subscriber, as the queue reads it, with the ticket it belongs to.</summary>
public sealed record QueuedEventNotification(int TicketId, int EventId, string SubscriberId, bool IsRead, string TicketTitle);
