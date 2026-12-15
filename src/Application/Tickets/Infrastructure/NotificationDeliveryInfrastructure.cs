using System.Net;
using System.Net.Mail;
using System.Net.Mime;
using Deskizr.Application.Tickets.Domain;
using SendGrid;
using SendGrid.Helpers.Mail;

namespace Deskizr.Application.Tickets.Infrastructure;

/// <summary>
/// Where the SendGrid client sends (roadmap item P-022): null for SendGrid's own API; a stand-in's address in the tests (the original has
/// no such setting, its client always calls SendGrid).
/// </summary>
public sealed record SendGridSetting(string? Host);

/// <summary>The delivery providers of the original (<c>TicketDesk.PushNotifications/Delivery/</c>) on the platform's SMTP client and the SendGrid package.</summary>
public sealed class NotificationDeliveryGateway(SendGridSetting sendGrid) : INotificationDeliveryGateway
{
    public Task<bool> SendAsync(DeliveryProviderSetting provider, QueuedMail mail, DeliveryDestination destination, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(mail);
        ArgumentNullException.ThrowIfNull(destination);
        return provider.Kind == DeliveryProviderKind.SendGrid
            ? SendGridAsync(provider.SendGrid(), mail, destination, cancellationToken)
            : SmtpAsync(provider.Smtp(), mail, destination, cancellationToken);
    }

    /// <summary>
    /// The original's <c>SmtpDeliveryProvider.SendNotificationAsync</c> (<c>SmtpDeliveryProvider.cs:36-68</c>): the mail with its text and
    /// HTML views, to the destination with the subscriber's name, from the configured sender, through the configured server; credentials
    /// only with a user name. A failure is thrown, as the original rethrows it.
    /// </summary>
    private static async Task<bool> SmtpAsync(SmtpConfiguration configuration, QueuedMail mail, DeliveryDestination destination, CancellationToken cancellationToken)
    {
        using var client = new SmtpClient(configuration.Server, configuration.Port) { EnableSsl = configuration.EnableSsl };
        if (!string.IsNullOrEmpty(configuration.UserName))
        {
            client.Credentials = new NetworkCredential(configuration.UserName, configuration.Password);
        }

        using var message = new MailMessage { Subject = mail.Subject, From = new MailAddress(configuration.FromAddress!, configuration.FromDisplayName) };
        message.To.Add(new MailAddress(destination.DestinationAddress!, destination.SubscriberName));
        message.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(mail.Text ?? string.Empty, System.Text.Encoding.UTF8, MediaTypeNames.Text.Plain));
        message.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(mail.Html ?? string.Empty, System.Text.Encoding.UTF8, MediaTypeNames.Text.Html));
        await client.SendMailAsync(message, cancellationToken);
        return true;
    }

    /// <summary>
    /// The original's <c>SendGridDeliveryProvider.SendNotificationAsync</c> (<c>SendGridDeliveryProvider.cs:41-108</c>): the HTML body only,
    /// to the destination with the subscriber's name, from the configured sender, click tracking as configured; sent whatever SendGrid
    /// answers. Open tracking on fails every send, as the original's message has no open tracking setting to switch on; any failure
    /// answers false.
    /// </summary>
    private async Task<bool> SendGridAsync(SendGridConfiguration configuration, QueuedMail mail, DeliveryDestination destination, CancellationToken cancellationToken)
    {
        try
        {
            if (configuration.EnableOpenTracking)
            {
                return false;
            }

            var message = new SendGridMessage
            {
                From = new EmailAddress(configuration.FromAddress, configuration.FromDisplayName),
                Subject = mail.Subject,
                Contents = [new Content(MediaTypeNames.Text.Html, mail.Html ?? string.Empty)],
                Personalizations = [new Personalization { Tos = [new EmailAddress(destination.DestinationAddress, destination.SubscriberName)] }],
                TrackingSettings = new TrackingSettings { ClickTracking = new ClickTracking() },
            };
            if (configuration.EnableClickTracking)
            {
                message.TrackingSettings.ClickTracking.Enable = true;
            }

            var options = new SendGridClientOptions { ApiKey = configuration.ApiKey };
            if (sendGrid.Host is { Length: > 0 } host)
            {
                options.Host = host;
            }

            await new SendGridClient(options).SendEmailAsync(message, cancellationToken);
            return true;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // The original catches every failure of the send and answers not sent (SendGridDeliveryProvider.cs:101-105).
            return false;
        }
    }
}
