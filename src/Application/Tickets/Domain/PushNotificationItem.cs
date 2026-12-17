namespace Deskizr.Application.Tickets.Domain;

/// <summary>
/// A queued notification for one destination (<c>notifications.PushNotificationItems</c>, <c>Model/PushNotificationItem.cs</c>); its
/// message the rendered mail as JSON (DEV-14).
/// </summary>
public sealed class PushNotificationItem
{
    public const string TicketSource = "ticket";

    public const string NewTicketSource = "new ticket";

    public int PushNotificationItemId { get; set; }

    public int ContentSourceId { get; set; }

    public required string ContentSourceType { get; set; }

    public required string SubscriberId { get; set; }

    public int DestinationId { get; set; }

    public DateTimeOffset CreatedDate { get; set; }

    public DateTimeOffset? ScheduledSendDate { get; set; }

    public PushNotificationItemStatus DeliveryStatus { get; set; }

    public int RetryCount { get; set; }

    public string? MessageContent { get; set; }
}
