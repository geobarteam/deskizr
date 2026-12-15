using System.Text.Json;
using System.Text.Json.Nodes;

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

/// <summary>
/// The push notification settings, one row kept as JSON (<c>notifications.ApplicationPushNotificationSettings</c>,
/// <c>TicketDesk.PushNotifications/Model/ApplicationPushNotificationSetting.cs</c>): read here for the notification queue; the settings page
/// is a later roadmap item's.
/// </summary>
public sealed class ApplicationPushNotificationSetting
{
    /// <summary>The one application name the original stores its settings under.</summary>
    public const string TicketDesk = "TicketDesk";

    /// <summary>
    /// The JSON of the original's default settings as Newtonsoft.Json writes them (<c>ApplicationPushNotificationSetting.cs:29-41, 110-197</c>):
    /// off, delivered every 2 minutes with 5 retries 2 minutes apart, consolidated over 2 to 10 minutes, the subscriber's own events left
    /// out, and the new ticket broadcast on, to all staff.
    /// </summary>
    public const string DefaultJson =
        """{"DeliveryProviderSettings":[],"IsEnabled":false,"IsBackgroundQueueEnabled":true,"DeliveryIntervalMinutes":2,"RetryAttempts":5,"RetryIntervalMinutes":2,"AntiNoiseSettings":{"IsConsolidationEnabled":true,"InitialConsolidationDelayMinutes":2,"MaxConsolidationDelayMinutes":10,"ExcludeSubscriberEvents":true},"BroadcastSettings":{"BroadcastMode":0,"IsBroadcastEnabled":true,"SendToCustomEmailAddress":null,"SendToCustomEmailDisplayName":null}}""";

    public required string ApplicationName { get; init; }

    public string? SettingsJson { get; set; }

    /// <summary>The settings the JSON holds, each part it leaves out at its default, as the original's deserialization into a new instance leaves it.</summary>
    public PushNotificationSettings Settings()
    {
        var json = JsonNode.Parse(string.IsNullOrEmpty(SettingsJson) ? DefaultJson : SettingsJson)!.AsObject();
        var antiNoise = json["AntiNoiseSettings"] as JsonObject;
        var broadcast = json["BroadcastSettings"] as JsonObject;
        return new PushNotificationSettings(
            Bool(json, "IsEnabled", false),
            new AntiNoiseSettings(
                Bool(antiNoise, "IsConsolidationEnabled", true),
                Int(antiNoise, "InitialConsolidationDelayMinutes", 2),
                Int(antiNoise, "MaxConsolidationDelayMinutes", 10),
                Bool(antiNoise, "ExcludeSubscriberEvents", true)),
            new BroadcastSettings(
                Bool(broadcast, "IsBroadcastEnabled", true),
                Int(broadcast, "BroadcastMode", 0) == 1,
                broadcast?["SendToCustomEmailAddress"]?.GetValue<string>(),
                broadcast?["SendToCustomEmailDisplayName"]?.GetValue<string>()));
    }

    private static bool Bool(JsonObject? json, string name, bool fallback) => json?[name] is { } value ? value.GetValue<bool>() : fallback;

    private static int Int(JsonObject? json, string name, int fallback) => json?[name] is { } value ? value.GetValue<int>() : fallback;
}

/// <summary>What the notification queue reads of the push notification settings.</summary>
public sealed record PushNotificationSettings(bool IsEnabled, AntiNoiseSettings AntiNoise, BroadcastSettings Broadcast);

/// <summary>The anti-noise settings (<c>ApplicationPushNotificationSetting.AntiNoiseSetting</c>).</summary>
public sealed record AntiNoiseSettings(bool IsConsolidationEnabled, int InitialConsolidationDelayMinutes, int MaxConsolidationDelayMinutes, bool ExcludeSubscriberEvents);

/// <summary>The new ticket broadcast's settings (<c>ApplicationPushNotificationSetting.BroadcastSetting</c>): the custom address when its mode is 1.</summary>
public sealed record BroadcastSettings(bool IsBroadcastEnabled, bool ToCustomAddress, string? CustomAddress, string? CustomDisplayName);

/// <summary>A subscriber's notification settings as the queue needs them: on or off, and their destinations.</summary>
public sealed record NotificationSubscriber(string SubscriberId, bool IsEnabled, IReadOnlyList<int> DestinationIds);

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

/// <summary>
/// A queued ticket notification: its item and the events it carries, and those cancelled since (<c>notifications.TicketPushNotificationItems</c>,
/// <c>Model/TicketPushNotificationItem.cs</c>), each list stored as ids joined by commas.
/// </summary>
public sealed class TicketPushNotificationItem
{
    public int PushNotificationItemId { get; set; }

    public required PushNotificationItem PushNotificationItem { get; set; }

    public string? TicketEventsList { get; set; }

    public string? CanceledEventsList { get; set; }

    public IReadOnlyList<int> TicketEvents => Ids(TicketEventsList);

    public IReadOnlyList<int> CanceledEvents => Ids(CanceledEventsList);

    /// <summary>
    /// The original's <c>TicketPushNotificationItem.AddNewEvent</c> (<c>TicketPushNotificationItem.cs:60-83</c>): the message replaced by the
    /// new one; a cancelled event moved to the cancelled ones, and the whole item cancelled when no event is left; another event added, and
    /// the send date moved out by the consolidation delay (<c>PushNotificationItem.GetSendDate</c>).
    /// </summary>
    public void AddEvent(int eventId, bool cancel, string message, AntiNoiseSettings antiNoise, bool subscriberEnabled, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(antiNoise);
        PushNotificationItem.MessageContent = message;
        if (cancel)
        {
            var events = TicketEvents.ToList();
            events.Remove(eventId);
            TicketEventsList = Join(events);
            CanceledEventsList = Join([.. CanceledEvents, eventId]);
            if (events.Count == 0)
            {
                PushNotificationItem.DeliveryStatus = PushNotificationItemStatus.Canceled;
                PushNotificationItem.ScheduledSendDate = null;
            }
        }
        else
        {
            TicketEventsList = Join([.. TicketEvents, eventId]);
            PushNotificationItem.ScheduledSendDate = ConsolidatedSendDate(antiNoise, subscriberEnabled, now);
        }
    }

    /// <summary>
    /// The original's <c>PushNotificationItem.GetSendDate</c> (<c>PushNotificationItem.cs:59-82</c>): left as it is unless the subscriber is
    /// on, consolidation is on and a send date is set; then the initial delay from now, cut so that the minutes part of the time waited so far
    /// and the delay stay within the maximum, as the original counts them.
    /// </summary>
    private DateTimeOffset? ConsolidatedSendDate(AntiNoiseSettings antiNoise, bool subscriberEnabled, DateTimeOffset now)
    {
        var item = PushNotificationItem;
        if (!subscriberEnabled || !antiNoise.IsConsolidationEnabled || !item.ScheduledSendDate.HasValue)
        {
            return item.ScheduledSendDate;
        }

        var waited = (now - item.CreatedDate).Minutes;
        var delay = Math.Min(antiNoise.InitialConsolidationDelayMinutes, antiNoise.MaxConsolidationDelayMinutes - waited);

        return now.AddMinutes(delay);
    }

    private static string Join(IEnumerable<int> ids) => string.Join(',', ids);

    private static int[] Ids(string? list) => string.IsNullOrEmpty(list) ? [] : [.. list.Split(',').Select(int.Parse)];
}

/// <summary>An event's notification of one subscriber, as the queue reads it, with the ticket it belongs to.</summary>
public sealed record QueuedEventNotification(int TicketId, int EventId, string SubscriberId, bool IsRead, string TicketTitle);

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
}

/// <summary>What the notification queue needs from the data store.</summary>
public interface INotificationQueueRepository
{
    /// <summary>The push notification settings, or null when none are stored.</summary>
    Task<ApplicationPushNotificationSetting?> SettingsAsync(CancellationToken cancellationToken);

    /// <summary>The notifications of these events, with their tickets' titles.</summary>
    Task<IReadOnlyList<QueuedEventNotification>> EventNotificationsAsync(IReadOnlyCollection<int> eventIds, CancellationToken cancellationToken);

    Task<int> ProjectCountAsync(CancellationToken cancellationToken);

    /// <summary>The ticket notifications of a ticket and a subscriber still scheduled, as stored (those added and not yet saved not among them).</summary>
    Task<IReadOnlyList<TicketPushNotificationItem>> ScheduledItemsAsync(int ticketId, string subscriberId, CancellationToken cancellationToken);

    /// <summary>The client setting <c>DefaultSiteRootUrl</c> of the application settings, empty when none is set (<c>ClientSettingExtensions.cs:12-15</c>).</summary>
    Task<string> SiteRootUrlAsync(CancellationToken cancellationToken);

    /// <summary>
    /// The next item due (<c>PushNotificationDeliveryManager.cs:99-121</c>): scheduled or retrying, its send date not after
    /// <paramref name="now"/>, the earliest send date first; null when none is.
    /// </summary>
    Task<PushNotificationItem?> NextDueAsync(DateTimeOffset now, CancellationToken cancellationToken);

    void Add(ApplicationPushNotificationSetting settings);

    void Add(PushNotificationItem item);

    void Add(TicketPushNotificationItem item);
}

/// <summary>The gateway to the queue of the events saved, which the API's hosted service takes into the notification queue (DEV-13).</summary>
public interface INotificationQueueGateway
{
    void Enqueue(IReadOnlyCollection<int> eventIds, IReadOnlyCollection<int> newTicketEventIds);
}
