using System.Globalization;
using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Domain;
using Deskizr.Application.Users.Queries.GetNotificationSubscriber;
using Deskizr.Contracts.Users;
using LanguageExt;
using EmailStrings = Deskizr.Contracts.Localization.Views.Emails.Strings;

namespace Deskizr.Application.Tickets.Handlers.QueueTicketNotifications;

/// <summary>The notification queue filled with the events one save added (roadmap item P-021).</summary>
public interface IQueueTicketNotificationsHandler
{
    Task<Either<Error, Unit>> Handle(Contracts.Tickets.QueueTicketNotifications command, CancellationToken cancellationToken);
}

/// <summary>
/// The original's background work after a save (<c>App_Start/Startup.PushNotifications.cs:178-257</c>): first the new ticket broadcast, one
/// item per notification of each create event and destination of the broadcast (<c>CreateNewTicketBroadcastNotification</c>); then, per
/// notification of each event, the subscriber's items (<c>CreateTicketEventNotifications</c>, <c>TdPushNotificationContext.cs:112-157</c>):
/// each item still scheduled for the ticket and the subscriber takes the event, and each destination without one gets a new item, unless it
/// would carry no event. An event the subscriber has read, that is their own, is cancelled under anti-noise. Each item carries the mail in
/// the culture of the request that saved (DEV-14).
/// </summary>
public sealed class QueueTicketNotificationsHandler(
    INotificationQueueRepository queue,
    IGetNotificationSubscriberQuery subscribers,
    IUnitOfWork unitOfWork,
    IClock clock) : IQueueTicketNotificationsHandler
{
    public async Task<Either<Error, Unit>> Handle(Contracts.Tickets.QueueTicketNotifications command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var culture = CultureInfo.GetCultureInfo(command.Culture);
        var settings = ((await queue.SettingsAsync(cancellationToken))?.Settings())
            ?? new ApplicationPushNotificationSetting { ApplicationName = ApplicationPushNotificationSetting.TicketDesk }.Settings();
        var multiProject = await queue.ProjectCountAsync(cancellationToken) > 1;
        var now = clock.Now;

        var created = await queue.EventNotificationsAsync(command.NewTicketEventIds, cancellationToken);
        if (created.Count > 0)
        {
            var broadcast = await SubscriberAsync(NotificationQueueRules.NewTicketBroadcast, cancellationToken);
            foreach (var note in created)
            {
                var message = NotificationQueueRules.Message(Subject(note, forNewTicket: true, culture), note.TicketId, forNewTicket: true, multiProject);
                foreach (var item in NotificationQueueRules.NewTicketItems(note.TicketId, message, broadcast, now))
                {
                    queue.Add(item);
                }
            }
        }

        foreach (var note in await queue.EventNotificationsAsync(command.EventIds, cancellationToken))
        {
            var subscriber = await SubscriberAsync(note.SubscriberId, cancellationToken);
            var cancel = settings.AntiNoise.ExcludeSubscriberEvents && note.IsRead;
            var message = NotificationQueueRules.Message(Subject(note, forNewTicket: false, culture), note.TicketId, forNewTicket: false, multiProject);
            var existing = await queue.ScheduledItemsAsync(note.TicketId, note.SubscriberId, cancellationToken);
            foreach (var item in existing)
            {
                item.AddEvent(note.EventId, cancel, message, settings.AntiNoise, subscriber.IsEnabled, now);
            }

            foreach (var item in NotificationQueueRules.NewEventItems(note, cancel, message, subscriber, settings.AntiNoise, now))
            {
                if (existing.All(found => found.PushNotificationItem.DestinationId != item.PushNotificationItem.DestinationId) && item.TicketEvents.Count > 0)
                {
                    queue.Add(item);
                }
            }
        }

        await unitOfWork.SaveAsync(cancellationToken);
        return Unit.Default;
    }

    /// <summary>The subject of the original's e-mail view (<c>Views/Emails/Ticket.cshtml:18</c>): marked new in the broadcast.</summary>
    private static string Subject(QueuedEventNotification note, bool forNewTicket, CultureInfo culture)
    {
        var subject = string.Format(culture, EmailStrings.ResourceManager.GetString(nameof(EmailStrings.Subject), culture)!, note.TicketId, note.TicketTitle);
        return forNewTicket ? $"[{EmailStrings.ResourceManager.GetString(nameof(EmailStrings.New), culture)}] {subject}" : subject;
    }

    private async Task<NotificationSubscriber> SubscriberAsync(string subscriberId, CancellationToken cancellationToken)
    {
        var found = (await subscribers.Execute(new GetNotificationSubscriber(subscriberId), cancellationToken))
            .IfLeft(new NotificationSubscriberDto(subscriberId, true, []));
        return new NotificationSubscriber(found.SubscriberId, found.IsEnabled, found.DestinationIds);
    }
}
