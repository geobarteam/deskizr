namespace Deskizr.Application.Tickets.Domain;

/// <summary>The queue's rules (<c>TdPushNotificationContext.AddNotifications</c> and the info classes of <c>TicketDesk.PushNotifications/Model/</c>).</summary>
public static class NotificationQueueRules
{
    /// <summary>The subscriber id of the new ticket broadcast's settings (<c>NewTicketPushNotificationInfo.cs:26</c>).</summary>
    public const string NewTicketBroadcast = "new ticket broadcast";

    /// <summary>
    /// The original's <c>TicketPushNotificationEventInfo.ToPushNotificationItems</c> (<c>TicketPushNotificationEventInfo.cs:33-73</c>): for each
    /// destination of the subscriber, an item scheduled after the initial consolidation delay (or at once without consolidation) with the
    /// event; cancelled, with no send date and the event among the cancelled ones, when the event is cancelled; disabled, with no send date,
    /// when the subscriber's notifications are off.
    /// </summary>
    public static IReadOnlyList<TicketPushNotificationItem> NewEventItems(
        QueuedEventNotification note, bool cancel, string message, NotificationSubscriber subscriber, AntiNoiseSettings antiNoise, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(note);
        ArgumentNullException.ThrowIfNull(subscriber);
        ArgumentNullException.ThrowIfNull(antiNoise);
        var status = !subscriber.IsEnabled ? PushNotificationItemStatus.Disabled : cancel ? PushNotificationItemStatus.Canceled : PushNotificationItemStatus.Scheduled;
        DateTimeOffset? send = cancel || !subscriber.IsEnabled ? null : now.AddMinutes(antiNoise.IsConsolidationEnabled ? antiNoise.InitialConsolidationDelayMinutes : 0);
        var eventId = note.EventId.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return [.. subscriber.DestinationIds.Select(destination => new TicketPushNotificationItem
        {
            PushNotificationItem = new PushNotificationItem
            {
                ContentSourceId = note.TicketId,
                ContentSourceType = PushNotificationItem.TicketSource,
                SubscriberId = note.SubscriberId,
                DestinationId = destination,
                DeliveryStatus = status,
                RetryCount = 0,
                CreatedDate = now,
                ScheduledSendDate = send,
                MessageContent = message,
            },
            TicketEventsList = cancel ? string.Empty : eventId,
            CanceledEventsList = cancel ? eventId : string.Empty,
        })];
    }

    /// <summary>
    /// The original's <c>NewTicketPushNotificationInfo.ToPushNotificationItems</c> (<c>NewTicketPushNotificationInfo.cs:16-39</c>): for each of
    /// the broadcast's destinations, an item to send at once, disabled when the broadcast is off.
    /// </summary>
    public static IReadOnlyList<PushNotificationItem> NewTicketItems(int ticketId, string message, NotificationSubscriber broadcast, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(broadcast);
        return [.. broadcast.DestinationIds.Select(destination => new PushNotificationItem
        {
            ContentSourceId = ticketId,
            ContentSourceType = PushNotificationItem.NewTicketSource,
            SubscriberId = NewTicketBroadcast,
            DestinationId = destination,
            DeliveryStatus = broadcast.IsEnabled ? PushNotificationItemStatus.Scheduled : PushNotificationItemStatus.Disabled,
            RetryCount = 0,
            CreatedDate = now,
            ScheduledSendDate = now,
            MessageContent = message,
        })];
    }

    /// <summary>
    /// The queued mail (DEV-14): the subject the original's e-mail view writes (<c>Views/Emails/Ticket.cshtml:18</c>), and what the mail's
    /// rendering needs to write its bodies (roadmap item P-022), as JSON in place of the original's serialized mail.
    /// </summary>
    public static string Message(string subject, int ticketId, bool forNewTicket, bool isMultiProject) =>
        new QueuedMail(subject, ticketId, forNewTicket, isMultiProject).ToJson();

    /// <summary>A mail's subject on one line (DEV-47): each run of line breaks becomes one space, so a title cannot add a header.</summary>
    public static string OneLine(string? subject) =>
        string.Join(' ', (subject ?? string.Empty).Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries));
}
