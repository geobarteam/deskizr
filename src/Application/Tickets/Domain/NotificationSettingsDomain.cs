using System.Globalization;
using System.Text.Json.Nodes;

namespace Deskizr.Application.Tickets.Domain;

/// <summary>The input a field of a provider's configuration takes (<c>Views/PushNotificationSettings/ConfigureDeliveryProvider.cshtml:61-83</c>).</summary>
public enum ProviderFieldType
{
    Text,
    Number,
    Password,
    Email,
    Checkbox,
}

/// <summary>
/// A property of a provider's configuration (<c>Delivery/SmtpDeliveryProviderConfiguration.cs</c>, <c>Delivery/SendGridDeliveryProviderConfiguration.cs</c>):
/// its name, its input, whether it is required, the resource names of its label, prompt and help, and its value in a new configuration.
/// </summary>
public sealed record ProviderField(string Name, ProviderFieldType Type, bool Required, string LabelKey, string? PromptKey, string? DescriptionKey, JsonNode? Default = null);

/// <summary>A delivery provider of the original: its kind, its key in the API's routes, the type name the original stores, its name's resource name and its fields in their order.</summary>
public sealed record DeliveryProviderType(DeliveryProviderKind Kind, string Key, string AssemblyQualifiedName, string NameKey, IReadOnlyList<ProviderField> Fields)
{
    /// <summary>The configuration a new provider of this type holds, every property in its order (the original's <c>JObject.FromObject</c> of a new configuration).</summary>
    public JsonObject DefaultConfiguration() => new(Fields.Select(field => KeyValuePair.Create(field.Name, field.Default?.DeepClone())));

    /// <summary>A stored configuration's value of a field, the default when the configuration leaves it out, as the original's deserialization into a new configuration does.</summary>
    public static JsonNode? ValueOf(JsonObject? configuration, ProviderField field)
    {
        ArgumentNullException.ThrowIfNull(field);
        return configuration is not null && configuration.TryGetPropertyValue(field.Name, out var value) ? value : field.Default;
    }
}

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

/// <summary>What the push notification settings page saves (<c>ApplicationPushNotificationSetting.cs</c>): every value of its form, a text left empty as null.</summary>
public sealed record NotificationSettingsValues(
    bool IsEnabled,
    bool IsBackgroundQueueEnabled,
    int DeliveryIntervalMinutes,
    int RetryAttempts,
    int RetryIntervalMinutes,
    bool IsBroadcastEnabled,
    int BroadcastMode,
    string? SendToCustomEmailAddress,
    string? SendToCustomEmailDisplayName,
    bool ExcludeSubscriberEvents,
    bool IsConsolidationEnabled,
    int InitialConsolidationDelayMinutes,
    int MaxConsolidationDelayMinutes);

/// <summary>A delivery provider as the settings store it: its type, whether it is on, and its configuration as stored (null for none).</summary>
public sealed record DeliveryProviderState(DeliveryProviderType Type, bool IsEnabled, JsonObject? Configuration);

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

/// <summary>
/// The gateway to the API's background notification work: the push notification settings changed, so the queue and the delivery read them
/// again, as the original's restart after the settings' save does (<c>PushNotificationSettingsController.cs:70</c>).
/// </summary>
public interface INotificationSettingsGateway
{
    void Changed();
}
