namespace Deskizr.Application.Tickets.Domain;

/// <summary>
/// The gateway to the delivery providers: the mail sent through the provider to the destination, true when sent. A send the provider
/// refuses or cannot make answers false, a failed attempt of the item (DEV-47), where the original's SMTP provider rethrows
/// (<c>SmtpDeliveryProvider.cs:60-65</c>); SendGrid answers false on a failure, as the original (<c>SendGridDeliveryProvider.cs:101-105</c>).
/// The item's id names it in the log of a failure, never the recipient.
/// </summary>
public interface INotificationDeliveryGateway
{
    Task<bool> SendAsync(int itemId, DeliveryProviderSetting provider, QueuedMail mail, DeliveryDestination destination, CancellationToken cancellationToken);
}
