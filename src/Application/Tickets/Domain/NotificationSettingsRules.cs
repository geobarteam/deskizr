using System.Globalization;
using System.Text.Json.Nodes;

namespace Deskizr.Application.Tickets.Domain;

/// <summary>The push notification settings page's rules on the stored settings (<c>PushNotificationSettingsController.cs</c>).</summary>
public static class NotificationSettingsRules
{
    /// <summary>The settings the JSON holds, as the page shows them, each part the JSON leaves out at its default.</summary>
    public static NotificationSettingsValues Values(string? settingsJson)
    {
        var json = Root(settingsJson);
        var antiNoise = json["AntiNoiseSettings"] as JsonObject;
        var broadcast = json["BroadcastSettings"] as JsonObject;
        return new NotificationSettingsValues(
            Bool(json, "IsEnabled", false),
            Bool(json, "IsBackgroundQueueEnabled", true),
            Int(json, "DeliveryIntervalMinutes", 2),
            Int(json, "RetryAttempts", 5),
            Int(json, "RetryIntervalMinutes", 2),
            Bool(broadcast, "IsBroadcastEnabled", true),
            Int(broadcast, "BroadcastMode", 0),
            broadcast?["SendToCustomEmailAddress"]?.GetValue<string>(),
            broadcast?["SendToCustomEmailDisplayName"]?.GetValue<string>(),
            Bool(antiNoise, "ExcludeSubscriberEvents", true),
            Bool(antiNoise, "IsConsolidationEnabled", true),
            Int(antiNoise, "InitialConsolidationDelayMinutes", 2),
            Int(antiNoise, "MaxConsolidationDelayMinutes", 10));
    }

    /// <summary>
    /// The original's <c>Index</c> post (<c>PushNotificationSettingsController.cs:56-73</c>): every value of the form replaced, the delivery
    /// providers kept as stored, written in the order the original's serialization writes them.
    /// </summary>
    public static string Change(string? settingsJson, NotificationSettingsValues values)
    {
        ArgumentNullException.ThrowIfNull(values);
        var providers = Root(settingsJson)["DeliveryProviderSettings"]?.DeepClone() ?? new JsonArray();
        return new JsonObject
        {
            ["DeliveryProviderSettings"] = providers,
            ["IsEnabled"] = values.IsEnabled,
            ["IsBackgroundQueueEnabled"] = values.IsBackgroundQueueEnabled,
            ["DeliveryIntervalMinutes"] = values.DeliveryIntervalMinutes,
            ["RetryAttempts"] = values.RetryAttempts,
            ["RetryIntervalMinutes"] = values.RetryIntervalMinutes,
            ["AntiNoiseSettings"] = new JsonObject
            {
                ["IsConsolidationEnabled"] = values.IsConsolidationEnabled,
                ["InitialConsolidationDelayMinutes"] = values.InitialConsolidationDelayMinutes,
                ["MaxConsolidationDelayMinutes"] = values.MaxConsolidationDelayMinutes,
                ["ExcludeSubscriberEvents"] = values.ExcludeSubscriberEvents,
            },
            ["BroadcastSettings"] = new JsonObject
            {
                ["BroadcastMode"] = values.BroadcastMode,
                ["IsBroadcastEnabled"] = values.IsBroadcastEnabled,
                ["SendToCustomEmailAddress"] = values.SendToCustomEmailAddress,
                ["SendToCustomEmailDisplayName"] = values.SendToCustomEmailDisplayName,
            },
        }.ToJsonString();
    }

    /// <summary>Every provider of the original, in its order, with its stored state; off and unconfigured when the settings hold none of it.</summary>
    public static IReadOnlyList<DeliveryProviderState> Providers(string? settingsJson)
    {
        var stored = (Root(settingsJson)["DeliveryProviderSettings"] as JsonArray ?? []).OfType<JsonObject>().ToList();
        return [.. DeliveryProviderTypes.All.Select(type =>
        {
            var entry = stored.FirstOrDefault(provider => DeliveryProviderSetting.KindOf(provider["ProviderAssemblyQualifiedName"]?.GetValue<string>()) == type.Kind);
            return new DeliveryProviderState(type, entry?["IsEnabled"] is { } on && on.GetValue<bool>(), entry?["ProviderConfigurationData"] as JsonObject);
        })];
    }

    /// <summary>
    /// The configuration a provider's form posts, as the original's <c>TryUpdateModel</c> on the configuration and <c>JObject.FromObject</c>
    /// write it (<c>PushNotificationSettingsController.cs:114-144</c>): every property in its order, a text left empty as null, a number
    /// as a number, a checkbox as true or false; a password left empty keeps the stored one (DEV-19). The names of the required fields
    /// left empty, and of the numbers that are none, in the fields' order; none when the configuration can be saved.
    /// </summary>
    public static (JsonObject Configuration, IReadOnlyList<ProviderField> Missing, IReadOnlyList<(ProviderField Field, string Value)> NotNumbers) Configure(
        DeliveryProviderType type, JsonObject? stored, IReadOnlyDictionary<string, string?> posted)
    {
        ArgumentNullException.ThrowIfNull(type);
        ArgumentNullException.ThrowIfNull(posted);
        var configuration = new JsonObject();
        var missing = new List<ProviderField>();
        var notNumbers = new List<(ProviderField, string)>();
        foreach (var field in type.Fields)
        {
            var text = posted.GetValueOrDefault(field.Name);
            text = string.IsNullOrEmpty(text) ? null : text;
            JsonNode? value;
            if (field.Type == ProviderFieldType.Checkbox)
            {
                value = string.Equals(text, "true", StringComparison.OrdinalIgnoreCase);
            }
            else if (field.Type == ProviderFieldType.Password && text is null)
            {
                value = DeliveryProviderType.ValueOf(stored, field)?.DeepClone();
            }
            else if (field.Type == ProviderFieldType.Number && text is not null)
            {
                var isNumber = int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number);
                value = isNumber ? number : null;
                if (!isNumber)
                {
                    notNumbers.Add((field, text));
                }
            }
            else
            {
                value = text;
            }

            if (field.Required && value is null)
            {
                missing.Add(field);
            }

            configuration[field.Name] = value;
        }

        return (configuration, missing, notNumbers);
    }

    /// <summary>
    /// The settings with a provider's state and configuration (<c>PushNotificationSettingsController.cs:137-139, 146-158</c>): its stored entry
    /// changed in place, or a new entry added after the others.
    /// </summary>
    public static string WithProvider(string? settingsJson, DeliveryProviderType type, bool isEnabled, JsonObject configuration)
    {
        ArgumentNullException.ThrowIfNull(type);
        var json = Root(settingsJson);
        if (json["DeliveryProviderSettings"] is not JsonArray providers)
        {
            providers = [];
            json["DeliveryProviderSettings"] = providers;
        }

        var entry = providers.OfType<JsonObject>().FirstOrDefault(provider => DeliveryProviderSetting.KindOf(provider["ProviderAssemblyQualifiedName"]?.GetValue<string>()) == type.Kind);
        if (entry is null)
        {
            entry = new JsonObject { ["ProviderAssemblyQualifiedName"] = type.AssemblyQualifiedName };
            providers.Add(entry);
        }

        entry["IsEnabled"] = isEnabled;
        entry["ProviderConfigurationData"] = configuration;
        return json.ToJsonString();
    }

    private static JsonObject Root(string? settingsJson) =>
        JsonNode.Parse(string.IsNullOrEmpty(settingsJson) ? ApplicationPushNotificationSetting.DefaultJson : settingsJson)!.AsObject();

    private static bool Bool(JsonObject? json, string name, bool fallback) => json?[name] is { } value ? value.GetValue<bool>() : fallback;

    private static int Int(JsonObject? json, string name, int fallback) => json?[name] is { } value ? value.GetValue<int>() : fallback;
}
