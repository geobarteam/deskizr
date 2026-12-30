using System.Text.Json.Nodes;

namespace Deskizr.Application.Tickets.Domain;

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
