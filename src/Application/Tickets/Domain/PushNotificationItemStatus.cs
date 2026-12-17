namespace Deskizr.Application.Tickets.Domain;

/// <summary>The state of a queued notification (<c>TicketDesk.PushNotifications/Model/PushNotificationItemStatus.cs</c>), stored as its number.</summary>
public enum PushNotificationItemStatus
{
    Scheduled,
    Sent,
    Retrying,
    Failed,
    Canceled,
    Disabled,
    NotAvailable,
}
