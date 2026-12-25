using Deskizr.Application.Shared.Infrastructure;
using Deskizr.Application.Tickets.Domain;
using Microsoft.EntityFrameworkCore;

namespace Deskizr.Application.Tickets.Infrastructure;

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
