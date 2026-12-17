namespace Deskizr.Contracts.Tickets;

/// <summary>
/// The events one save added, for the notification queue (roadmap item P-021, the original's <c>TdDomainContext.NotificationsCreated</c>
/// and <c>TicketsCreated</c>): every event the save added, and the create events of the tickets it created, with the culture of the request
/// that saved them, which the original's background work carries on.
/// </summary>
public sealed record QueueTicketNotifications(int[] EventIds, int[] NewTicketEventIds, string Culture);
