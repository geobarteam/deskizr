using System.Text.Json.Nodes;

namespace Deskizr.Application.Tickets.Domain;

/// <summary>
/// The push notification settings, one row kept as JSON (<c>notifications.ApplicationPushNotificationSettings</c>,
/// <c>TicketDesk.PushNotifications/Model/ApplicationPushNotificationSetting.cs</c>): read here for the notification queue; the settings page
/// is a later roadmap item's.
/// </summary>
public sealed class ApplicationPushNotificationSetting
{
    /// <summary>The one application name the original stores its settings under.</summary>
    public const string TicketDesk = "TicketDesk";

    /// <summary>
    /// The JSON of the original's default settings as Newtonsoft.Json writes them (<c>ApplicationPushNotificationSetting.cs:29-41, 110-197</c>):
    /// off, delivered every 2 minutes with 5 retries 2 minutes apart, consolidated over 2 to 10 minutes, the subscriber's own events left
    /// out, and the new ticket broadcast on, to all staff.
    /// </summary>
    public const string DefaultJson =
        """{"DeliveryProviderSettings":[],"IsEnabled":false,"IsBackgroundQueueEnabled":true,"DeliveryIntervalMinutes":2,"RetryAttempts":5,"RetryIntervalMinutes":2,"AntiNoiseSettings":{"IsConsolidationEnabled":true,"InitialConsolidationDelayMinutes":2,"MaxConsolidationDelayMinutes":10,"ExcludeSubscriberEvents":true},"BroadcastSettings":{"BroadcastMode":0,"IsBroadcastEnabled":true,"SendToCustomEmailAddress":null,"SendToCustomEmailDisplayName":null}}""";

    public required string ApplicationName { get; init; }

    public string? SettingsJson { get; set; }

    /// <summary>The settings the JSON holds, each part it leaves out at its default, as the original's deserialization into a new instance leaves it.</summary>
    public PushNotificationSettings Settings()
    {
        var json = JsonNode.Parse(string.IsNullOrEmpty(SettingsJson) ? DefaultJson : SettingsJson)!.AsObject();
        var antiNoise = json["AntiNoiseSettings"] as JsonObject;
        var broadcast = json["BroadcastSettings"] as JsonObject;
        return new PushNotificationSettings(
            Bool(json, "IsEnabled", false),
            new AntiNoiseSettings(
                Bool(antiNoise, "IsConsolidationEnabled", true),
                Int(antiNoise, "InitialConsolidationDelayMinutes", 2),
                Int(antiNoise, "MaxConsolidationDelayMinutes", 10),
                Bool(antiNoise, "ExcludeSubscriberEvents", true)),
            new BroadcastSettings(
                Bool(broadcast, "IsBroadcastEnabled", true),
                Int(broadcast, "BroadcastMode", 0) == 1,
                broadcast?["SendToCustomEmailAddress"]?.GetValue<string>(),
                broadcast?["SendToCustomEmailDisplayName"]?.GetValue<string>()));
    }

    private static bool Bool(JsonObject? json, string name, bool fallback) => json?[name] is { } value ? value.GetValue<bool>() : fallback;

    private static int Int(JsonObject? json, string name, int fallback) => json?[name] is { } value ? value.GetValue<int>() : fallback;
}
