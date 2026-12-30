namespace Deskizr.Application.Tickets.Domain;

/// <summary>The delivery providers the original offers (<c>PushNotificationSettingsController.cs:75-99</c>), in the order its list shows them.</summary>
public static class DeliveryProviderTypes
{
    private const string Assembly = ", TicketDesk.PushNotifications, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null";

    public static readonly DeliveryProviderType SendGrid = new(
        DeliveryProviderKind.SendGrid,
        "sendgrid",
        "TicketDesk.PushNotifications.Delivery.SendGridDeliveryProvider" + Assembly,
        "SendGridProvider",
        [
            new("ApiKey", ProviderFieldType.Password, true, "ApiKey", null, "ApiKey_Description"),
            new("FromAddress", ProviderFieldType.Email, true, "FromAddress", null, "FromAddress_Description"),
            new("FromDisplayName", ProviderFieldType.Text, true, "FromDisplayName", null, "FromDisplayName_Description"),
            new("EnableClickTracking", ProviderFieldType.Checkbox, false, "ClickTracking", "ClickTracking_Prompt", "ClickTracking_Description"),
            new("EnableOpenTracking", ProviderFieldType.Checkbox, false, "OpenTracking", "OpenTracking_Prompt", "OpenTracking_Description"),
            new("EnableGravatar", ProviderFieldType.Checkbox, false, "Gravatar", "Gravatar_Prompt", "Gravatar_Description"),
            new("SendToSink", ProviderFieldType.Checkbox, false, "SendToSink", "SendToSink_Prompt", "SendToSink_Description"),
        ]);

    public static readonly DeliveryProviderType Smtp = new(
        DeliveryProviderKind.Smtp,
        "smtp",
        "TicketDesk.PushNotifications.Delivery.SmtpDeliveryProvider" + Assembly,
        "SMTPProvider",
        [
            new("SmtpServer", ProviderFieldType.Text, true, "SMTPServerName", null, null, "localhost"),
            new("SmtpPort", ProviderFieldType.Number, false, "SMTPPort", null, null, 25),
            new("EnableSsl", ProviderFieldType.Checkbox, false, "EnableSSL", null, null, false),
            new("SmtpUserName", ProviderFieldType.Text, false, "SMTPUserName", null, "SMTPUserName_Description"),
            new("SmtpPassword", ProviderFieldType.Password, false, "SMTPPassword", null, "SMTPPassword_Description"),
            new("SmtpFromAddress", ProviderFieldType.Email, true, "SMTPFromAddress", null, "SMTPFromAddress_Description"),
            new("SmtpFromDisplayName", ProviderFieldType.Text, true, "SMTPFromDisplayName", null, "SMTPFromDisplayName_Description", "TicketDesk"),
        ]);

    public static IReadOnlyList<DeliveryProviderType> All { get; } = [SendGrid, Smtp];

    /// <summary>The provider of a route's key, null for one the original does not have.</summary>
    public static DeliveryProviderType? Find(string? key) => All.FirstOrDefault(type => type.Key == key);
}
