namespace Deskizr.Application.Tickets.Domain;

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
