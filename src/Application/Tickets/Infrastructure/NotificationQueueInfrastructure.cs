using System.Globalization;
using System.Threading.Channels;
using Deskizr.Application.Shared.Infrastructure;
using Deskizr.Application.Tickets.Domain;
using Deskizr.Contracts.Tickets;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Deskizr.Application.Tickets.Infrastructure;

/// <summary><c>notifications.ApplicationPushNotificationSettings</c> as the migration script makes it.</summary>
public sealed class ApplicationPushNotificationSettingMapping : IEntityTypeConfiguration<ApplicationPushNotificationSetting>
{
    public void Configure(EntityTypeBuilder<ApplicationPushNotificationSetting> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("ApplicationPushNotificationSettings", "notifications");
        builder.HasKey(settings => settings.ApplicationName);
        builder.Property(settings => settings.SettingsJson).HasColumnName("PushNotificationSettingsJson");
    }
}

/// <summary><c>notifications.PushNotificationItems</c>.</summary>
public sealed class PushNotificationItemMapping : IEntityTypeConfiguration<PushNotificationItem>
{
    public void Configure(EntityTypeBuilder<PushNotificationItem> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("PushNotificationItems", "notifications");
        builder.HasKey(item => item.PushNotificationItemId);
    }
}

/// <summary><c>notifications.TicketPushNotificationItems</c>, sharing its key with its item.</summary>
public sealed class TicketPushNotificationItemMapping : IEntityTypeConfiguration<TicketPushNotificationItem>
{
    public void Configure(EntityTypeBuilder<TicketPushNotificationItem> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("TicketPushNotificationItems", "notifications");
        builder.HasKey(item => item.PushNotificationItemId);
        builder.Property(item => item.PushNotificationItemId).ValueGeneratedNever();
        builder.HasOne(item => item.PushNotificationItem).WithOne().HasForeignKey<TicketPushNotificationItem>(item => item.PushNotificationItemId);
        builder.Ignore(item => item.TicketEvents);
        builder.Ignore(item => item.CanceledEvents);
    }
}

/// <summary>The notification queue on the data store.</summary>
public sealed class NotificationQueueRepository(DataStore store) : INotificationQueueRepository
{
    public Task<ApplicationPushNotificationSetting?> SettingsAsync(CancellationToken cancellationToken) =>
        store.Set<ApplicationPushNotificationSetting>().SingleOrDefaultAsync(settings => settings.ApplicationName == ApplicationPushNotificationSetting.TicketDesk, cancellationToken);

    public async Task<IReadOnlyList<QueuedEventNotification>> EventNotificationsAsync(IReadOnlyCollection<int> eventIds, CancellationToken cancellationToken) =>
        eventIds.Count == 0
            ? []
            : await store.Set<TicketEventNotification>().AsNoTracking()
                .Where(note => eventIds.Contains(note.EventId))
                .Join(store.Set<Ticket>(), note => note.TicketId, ticket => ticket.TicketId, (note, ticket) => new QueuedEventNotification(note.TicketId, note.EventId, note.SubscriberId, note.IsRead, ticket.Title))
                .ToListAsync(cancellationToken);

    public Task<int> ProjectCountAsync(CancellationToken cancellationToken) => store.Set<Project>().CountAsync(cancellationToken);

    public async Task<IReadOnlyList<TicketPushNotificationItem>> ScheduledItemsAsync(int ticketId, string subscriberId, CancellationToken cancellationToken) =>
        await store.Set<TicketPushNotificationItem>().Include(item => item.PushNotificationItem)
            .Where(item => item.PushNotificationItem.ContentSourceId == ticketId
                && item.PushNotificationItem.ContentSourceType == PushNotificationItem.TicketSource
                && item.PushNotificationItem.SubscriberId == subscriberId
                && item.PushNotificationItem.DeliveryStatus == PushNotificationItemStatus.Scheduled)
            .ToListAsync(cancellationToken);

    public async Task<string> SiteRootUrlAsync(CancellationToken cancellationToken) =>
        (await store.Set<ApplicationSetting>().AsNoTracking().SingleOrDefaultAsync(settings => settings.ApplicationName == ApplicationSetting.TicketDesk, cancellationToken))
            ?.DefaultSiteRootUrl() ?? string.Empty;

    public Task<PushNotificationItem?> NextDueAsync(DateTimeOffset now, CancellationToken cancellationToken) =>
        store.Set<PushNotificationItem>()
            .Where(item => (item.DeliveryStatus == PushNotificationItemStatus.Scheduled || item.DeliveryStatus == PushNotificationItemStatus.Retrying)
                && item.ScheduledSendDate <= now)
            .OrderBy(item => item.ScheduledSendDate)
            .FirstOrDefaultAsync(cancellationToken);

    public void Add(ApplicationPushNotificationSetting settings) => store.Add(settings);

    public void Add(PushNotificationItem item) => store.Add(item);

    public void Add(TicketPushNotificationItem item) => store.Add(item);
}

/// <summary>The events saved and not yet queued as notifications, for the API's life (DEV-13): the hosted service of the API reads them.</summary>
public sealed class SavedEventsChannel
{
    private readonly Channel<QueueTicketNotifications> _saved = Channel.CreateUnbounded<QueueTicketNotifications>();

    public ChannelReader<QueueTicketNotifications> Reader => _saved.Reader;

    public void Add(QueueTicketNotifications events) => _saved.Writer.TryWrite(events);
}

/// <summary>
/// The push notification settings' changes, for the API's life (roadmap item P-023): a token that is cancelled when the settings change,
/// and a new one for the next change. The hosted services of the queue and the delivery read the settings again then, in place of the
/// original's restart after a save.
/// </summary>
public sealed class NotificationSettingsSignal : IDisposable
{
    private CancellationTokenSource _changes = new();

    /// <summary>Cancelled at the next change of the settings.</summary>
    public CancellationToken Changed => Volatile.Read(ref _changes).Token;

    public void Raise()
    {
        using var previous = Interlocked.Exchange(ref _changes, new CancellationTokenSource());
        previous.Cancel();
    }

    public void Dispose() => _changes.Dispose();
}

/// <summary>Each save of the push notification settings raises the signal.</summary>
public sealed class NotificationSettingsSignalGateway(NotificationSettingsSignal signal) : INotificationSettingsGateway
{
    public void Changed() => signal.Raise();
}

/// <summary>Each save's events, with the culture of the request that saved them.</summary>
public sealed class SavedEventsChannelGateway(SavedEventsChannel queue) : INotificationQueueGateway
{
    public void Enqueue(IReadOnlyCollection<int> eventIds, IReadOnlyCollection<int> newTicketEventIds) =>
        queue.Add(new QueueTicketNotifications([.. eventIds], [.. newTicketEventIds], CultureInfo.CurrentUICulture.Name));
}
