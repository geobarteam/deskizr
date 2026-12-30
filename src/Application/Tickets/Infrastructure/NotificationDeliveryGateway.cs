using System.Net;
using System.Net.Mail;
using System.Net.Mime;
using Deskizr.Application.Tickets.Domain;
using Microsoft.Extensions.Logging;
using SendGrid;
using SendGrid.Helpers.Mail;

namespace Deskizr.Application.Tickets.Infrastructure;

/// <summary>The delivery providers of the original (<c>TicketDesk.PushNotifications/Delivery/</c>) on the platform's SMTP client and the SendGrid package.</summary>
public sealed partial class NotificationDeliveryGateway(SendGridSetting sendGrid, ILogger<NotificationDeliveryGateway> logger) : INotificationDeliveryGateway
{
    public async Task<bool> SendAsync(int itemId, DeliveryProviderSetting provider, QueuedMail mail, DeliveryDestination destination, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(mail);
        ArgumentNullException.ThrowIfNull(destination);
        // The subject on one line (DEV-47), also for a mail queued before the queue made it so.
        var oneLine = mail with { Subject = NotificationQueueRules.OneLine(mail.Subject) };
        if (provider.Kind == DeliveryProviderKind.SendGrid)
        {
            return await SendGridAsync(provider.SendGrid(), oneLine, destination, cancellationToken);
        }

        try
        {
            return await SmtpAsync(provider.Smtp(), oneLine, destination, cancellationToken);
        }
        catch (Exception exception) when (!(exception is OperationCanceledException && cancellationToken.IsCancellationRequested))
        {
            // Any failure of this item's send (refused, unreachable, an address MailAddress refuses, no sender, no server) is a failed attempt
            // of the item (DEV-47), so one bad item never stops the mail behind it; only the round's cancellation ends the round. The log names
            // the item and the failure's type, never its message or an address (F-13).
            LogSendFailed(logger, exception.GetType().Name, itemId);
            return false;
        }
    }

    /// <summary>
    /// The original's <c>SmtpDeliveryProvider.SendNotificationAsync</c> (<c>SmtpDeliveryProvider.cs:36-68</c>): the mail with its text and
    /// HTML views, to the destination with the subscriber's name, from the configured sender, through the configured server; credentials
    /// only with a user name. A failure is thrown, and <see cref="SendAsync"/> counts it as a failed attempt (DEV-47).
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

    [LoggerMessage(Level = LogLevel.Warning, Message = "A notification send failed with {ExceptionType} for item {ItemId}.")]
    private static partial void LogSendFailed(ILogger logger, string exceptionType, int itemId);
}
