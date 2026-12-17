namespace Deskizr.Application.Tickets.Domain;

/// <summary>The delivery's rules (<c>PushNotificationDeliveryManager.cs</c>, <c>Delivery/Base/PushNotificationDeliveryProviderBase.cs</c>).</summary>
public static class NotificationDeliveryRules
{
    /// <summary>The destination type of every provider the original has (<c>EmailDeliveryProviderBase.cs:27-30</c>).</summary>
    public const string EmailDestination = "email";

    /// <summary>
    /// The provider of a destination (<c>PushNotificationDeliveryManager.cs:142-147</c>): the first enabled one; every provider of the
    /// original sends e-mail, so a destination of another type has none. A provider the port does not know fails the round, as the
    /// original's null provider does when the list is searched.
    /// </summary>
    public static DeliveryProviderSetting? ProviderFor(DeliverySettings settings, string? destinationType)
    {
        ArgumentNullException.ThrowIfNull(settings);
        foreach (var provider in settings.Providers.Where(provider => provider.IsEnabled))
        {
            if (provider.Kind is null)
            {
                throw new InvalidOperationException("A delivery provider of the push notification settings is not known.");
            }

            if (destinationType == EmailDestination)
            {
                return provider;
            }
        }

        return null;
    }

    /// <summary>
    /// The original's <c>SendReadyMessageAsync</c> (<c>PushNotificationDeliveryProviderBase.cs:30-67</c>) after an attempt: a retry counted
    /// when the item was already retrying; sent, with no send date left; otherwise retried while the count is within the maximum, its send
    /// date moved by the retry interval XOR the count (the original's <c>^</c>), or failed, with no send date left.
    /// </summary>
    public static void Apply(PushNotificationItem item, bool sent, int retryAttempts, int retryIntervalMinutes)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (item.DeliveryStatus == PushNotificationItemStatus.Retrying)
        {
            item.RetryCount++;
        }

        if (sent)
        {
            item.DeliveryStatus = PushNotificationItemStatus.Sent;
            item.ScheduledSendDate = null;
        }
        else if (item.RetryCount <= retryAttempts)
        {
            item.DeliveryStatus = PushNotificationItemStatus.Retrying;
            item.ScheduledSendDate = item.ScheduledSendDate?.AddMinutes(retryIntervalMinutes ^ item.RetryCount);
        }
        else
        {
            item.DeliveryStatus = PushNotificationItemStatus.Failed;
            item.ScheduledSendDate = null;
        }
    }

    /// <summary>No provider for the destination (<c>PushNotificationDeliveryManager.cs:148-153</c>): not available, with no send date left.</summary>
    public static void NotAvailable(PushNotificationItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        item.DeliveryStatus = PushNotificationItemStatus.NotAvailable;
        item.ScheduledSendDate = null;
    }
}
