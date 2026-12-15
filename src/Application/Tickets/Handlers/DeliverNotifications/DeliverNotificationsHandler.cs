using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Domain;
using Deskizr.Application.Users.Queries.GetNotificationDestination;
using Deskizr.Contracts.Tickets;
using LanguageExt;

namespace Deskizr.Application.Tickets.Handlers.DeliverNotifications;

/// <summary>One round of the delivery of the queued notifications (roadmap item P-022).</summary>
public interface IDeliverNotificationsHandler
{
    Task<Either<Error, DeliveryRoundDto>> Handle(Contracts.Tickets.DeliverNotifications command, CancellationToken cancellationToken);
}

/// <summary>
/// The original's scheduler round (<c>InProcessPushNotificationScheduler.cs:32-46</c>, <c>PushNotificationDeliveryManager.cs:99-155</c>):
/// while an item is due, the next one is taken, its destination's provider sends it, and the outcome is saved before the next one; an item
/// whose destination has no provider is not available. A provider that throws (SMTP refused or unreachable) ends the round with nothing
/// of that item saved, as the original's exception ends its background work item. The round reads the settings first: off, it sends
/// nothing and says so.
/// </summary>
public sealed class DeliverNotificationsHandler(
    INotificationQueueRepository queue,
    IGetNotificationDestinationQuery destinations,
    INotificationDeliveryGateway delivery,
    IUnitOfWork unitOfWork,
    IClock clock) : IDeliverNotificationsHandler
{
    public async Task<Either<Error, DeliveryRoundDto>> Handle(Contracts.Tickets.DeliverNotifications command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var settings = DeliverySettings.From((await queue.SettingsAsync(cancellationToken))?.SettingsJson);
        if (!settings.IsEnabled)
        {
            return new DeliveryRoundDto(false, settings.DeliveryIntervalMinutes, 0);
        }

        var delivered = 0;
        while (await queue.NextDueAsync(clock.Now, cancellationToken) is { } item)
        {
            var destination = (await destinations.Execute(new Contracts.Users.GetNotificationDestination(item.DestinationId), cancellationToken))
                .OrThrow("The destination of a queued notification could not be read");
            var provider = NotificationDeliveryRules.ProviderFor(settings, destination.DestinationType);
            if (provider is null)
            {
                NotificationDeliveryRules.NotAvailable(item);
            }
            else
            {
                var sent = QueuedMail.FromJson(item.MessageContent) is { } mail
                    && await delivery.SendAsync(
                        provider, mail, new DeliveryDestination(destination.DestinationType, destination.DestinationAddress, destination.SubscriberName), cancellationToken);
                NotificationDeliveryRules.Apply(item, sent, settings.RetryAttempts, settings.RetryIntervalMinutes);
            }

            await unitOfWork.SaveAsync(cancellationToken);
            delivered++;
        }

        return new DeliveryRoundDto(true, settings.DeliveryIntervalMinutes, delivered);
    }
}
