namespace Deskizr.Application.Tickets.Domain;

/// <summary>
/// The gateway to the delivery providers: the mail sent through the provider to the destination. SMTP throws when the server refuses or
/// cannot be reached, as the original's provider rethrows (<c>SmtpDeliveryProvider.cs:60-65</c>); SendGrid answers false on a failure
/// (<c>SendGridDeliveryProvider.cs:101-105</c>).
/// </summary>
public interface INotificationDeliveryGateway
{
    Task<bool> SendAsync(DeliveryProviderSetting provider, QueuedMail mail, DeliveryDestination destination, CancellationToken cancellationToken);
}
