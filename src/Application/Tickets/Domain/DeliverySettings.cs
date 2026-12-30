using System.Text.Json.Nodes;

namespace Deskizr.Application.Tickets.Domain;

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
