using System.Text.Json.Nodes;

namespace Deskizr.Application.Tickets.Domain;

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
