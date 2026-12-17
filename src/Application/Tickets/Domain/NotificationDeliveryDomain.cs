using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Deskizr.Application.Tickets.Domain;

/// <summary>
/// The queued mail (DEV-14), stored as JSON in the queued item's message: the subject the original's e-mail view writes
/// (<c>Views/Emails/Ticket.cshtml:18</c>), what it was rendered from, and its HTML and text bodies, rendered when the item is queued, as the
/// original renders the mail then (<c>TicketEventNotificationExtensions.cs:75-92</c>; roadmap item P-022).
/// </summary>
public sealed record QueuedMail(string Subject, int TicketId, bool ForNewTicket, bool IsMultiProject, string? Html = null, string? Text = null)
{
    private static readonly JsonSerializerOptions s_options = new() { DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull };

    public string ToJson() => JsonSerializer.Serialize(this, s_options);

    /// <summary>The mail a queued item's message holds; null for a message that is none.</summary>
    public static QueuedMail? FromJson(string? json)
    {
        if (string.IsNullOrEmpty(json))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<QueuedMail>(json);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}

/// <summary>What the ticket e-mail is rendered from (the original's <c>Models/TicketEmail.cs</c>), with the cultures it is written in.</summary>
/// <param name="Ticket">The ticket as its page shows it, its users by their display names.</param>
/// <param name="SiteRootUrl">The client setting <c>DefaultSiteRootUrl</c>, empty when none is set.</param>
/// <param name="IsMultiProject">More than one project: the HTML body names the ticket's project.</param>
/// <param name="ForNewTicket">The new ticket broadcast's mail.</param>
/// <param name="Language">The culture of the request that saved, for the texts.</param>
/// <param name="Formats">The server's own culture, for the dates and times, as the original's background work writes them.</param>
public sealed record TicketEmail(EmailTicket Ticket, string SiteRootUrl, bool IsMultiProject, bool ForNewTicket, CultureInfo Language, CultureInfo Formats);

/// <summary>The ticket as the e-mail shows it: its users by their display names (null for none), its details as sanitized HTML, its events newest first.</summary>
public sealed record EmailTicket(
    int TicketId,
    string Title,
    string StatusName,
    string? ProjectName,
    IReadOnlyList<string> Tags,
    string? Priority,
    string Category,
    string TicketType,
    string? AssignedToName,
    string? OwnerName,
    string? LastUpdateByName,
    DateTimeOffset LastUpdateDate,
    string DetailsHtml,
    IReadOnlyList<EmailTicketEvent> Events);

/// <summary>An event of the ticket as the e-mail shows it, its comment as sanitized HTML or null.</summary>
public sealed record EmailTicketEvent(string? EventByName, string? EventDescription, DateTimeOffset EventDate, string? CommentHtml);

/// <summary>The ticket e-mail's two bodies.</summary>
public sealed record RenderedTicketEmail(string Html, string Text);

/// <summary>
/// The renderer of the ticket e-mail (DEV-16: the platform's <c>HtmlRenderer</c> in place of Postal), implemented by the API as the mail
/// sender is (BR-7), since it needs the web framework, as the original's views <c>Views/Emails/Ticket.Html.cshtml</c> and
/// <c>Ticket.Text.cshtml</c> write it.
/// </summary>
public interface ITicketEmailRenderer
{
    Task<RenderedTicketEmail> RenderAsync(TicketEmail email, CancellationToken cancellationToken);
}

/// <summary>The delivery providers of the original (<c>TicketDesk.PushNotifications/Delivery/</c>), by the type name its settings store.</summary>
public enum DeliveryProviderKind
{
    Smtp,
    SendGrid,
}

/// <summary>
/// One delivery provider of the push notification settings (<c>ApplicationPushNotificationSetting.PushNotificationDeliveryProviderSetting</c>):
/// its kind, read from the assembly-qualified type name the original stores, null for a type the port does not know; on or off; and its
/// configuration as stored.
/// </summary>
public sealed record DeliveryProviderSetting(DeliveryProviderKind? Kind, bool IsEnabled, JsonObject? Configuration)
{
    /// <summary>The kind the stored type name names: its full type name, before the assembly part.</summary>
    public static DeliveryProviderKind? KindOf(string? assemblyQualifiedName) =>
        assemblyQualifiedName?.Split(',')[0].Trim() switch
        {
            "TicketDesk.PushNotifications.Delivery.SmtpDeliveryProvider" => DeliveryProviderKind.Smtp,
            "TicketDesk.PushNotifications.Delivery.SendGridDeliveryProvider" => DeliveryProviderKind.SendGrid,
            _ => null,
        };

    /// <summary>The SMTP configuration, each value the stored configuration leaves out at its default (<c>SmtpDeliveryProviderConfiguration.cs:22-29</c>).</summary>
    public SmtpConfiguration Smtp() => new(
        Text("SmtpServer"),
        Configuration?["SmtpPort"] is { } port ? port.GetValue<int>() : 25,
        Configuration?["EnableSsl"] is { } ssl && ssl.GetValue<bool>(),
        Text("SmtpUserName"),
        Text("SmtpPassword"),
        Text("SmtpFromAddress"),
        Text("SmtpFromDisplayName"));

    /// <summary>The SendGrid configuration (<c>SendGridDeliveryProviderConfiguration.cs</c>).</summary>
    public SendGridConfiguration SendGrid() => new(
        Text("ApiKey"),
        Text("FromAddress"),
        Text("FromDisplayName"),
        Configuration?["EnableClickTracking"] is { } click && click.GetValue<bool>(),
        Configuration?["EnableOpenTracking"] is { } open && open.GetValue<bool>());

    /// <summary>A value present in the stored configuration; when it is set but null, the original's deserialization keeps null too.</summary>
    private string? Text(string name) =>
        Configuration is null || !Configuration.ContainsKey(name) ? Default(name) : Configuration[name]?.GetValue<string>();

    private static string? Default(string name) => name switch
    {
        "SmtpServer" => "localhost",
        "SmtpFromDisplayName" => "TicketDesk",
        _ => null,
    };
}

/// <summary>The SMTP provider's configuration.</summary>
public sealed record SmtpConfiguration(string? Server, int Port, bool EnableSsl, string? UserName, string? Password, string? FromAddress, string? FromDisplayName);

/// <summary>The SendGrid provider's configuration.</summary>
public sealed record SendGridConfiguration(string? ApiKey, string? FromAddress, string? FromDisplayName, bool EnableClickTracking, bool EnableOpenTracking);

/// <summary>What the delivery reads of the push notification settings.</summary>
public sealed record DeliverySettings(bool IsEnabled, int DeliveryIntervalMinutes, int RetryAttempts, int RetryIntervalMinutes, IReadOnlyList<DeliveryProviderSetting> Providers)
{
    /// <summary>The settings the JSON holds, each part it leaves out at the original's default (<c>ApplicationPushNotificationSetting.cs:29-41</c>).</summary>
    public static DeliverySettings From(string? settingsJson)
    {
        var json = JsonNode.Parse(string.IsNullOrEmpty(settingsJson) ? ApplicationPushNotificationSetting.DefaultJson : settingsJson)!.AsObject();
        var providers = json["DeliveryProviderSettings"] as JsonArray ?? [];
        return new DeliverySettings(
            json[nameof(IsEnabled)] is { } enabled && enabled.GetValue<bool>(),
            json[nameof(DeliveryIntervalMinutes)] is { } interval ? interval.GetValue<int>() : 2,
            json[nameof(RetryAttempts)] is { } attempts ? attempts.GetValue<int>() : 5,
            json[nameof(RetryIntervalMinutes)] is { } retry ? retry.GetValue<int>() : 2,
            [.. providers.OfType<JsonObject>().Select(provider => new DeliveryProviderSetting(
                DeliveryProviderSetting.KindOf(provider["ProviderAssemblyQualifiedName"]?.GetValue<string>()),
                provider[nameof(DeliveryProviderSetting.IsEnabled)] is { } on && on.GetValue<bool>(),
                provider["ProviderConfigurationData"] as JsonObject))]);
    }
}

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

/// <summary>
/// The gateway to the delivery providers: the mail sent through the provider to the destination. SMTP throws when the server refuses or
/// cannot be reached, as the original's provider rethrows (<c>SmtpDeliveryProvider.cs:60-65</c>); SendGrid answers false on a failure
/// (<c>SendGridDeliveryProvider.cs:101-105</c>).
/// </summary>
public interface INotificationDeliveryGateway
{
    Task<bool> SendAsync(DeliveryProviderSetting provider, QueuedMail mail, DeliveryDestination destination, CancellationToken cancellationToken);
}

/// <summary>Where a queued item goes: the destination's type, its address and the subscriber's name the mail is addressed to.</summary>
public sealed record DeliveryDestination(string? DestinationType, string? DestinationAddress, string? SubscriberName);
