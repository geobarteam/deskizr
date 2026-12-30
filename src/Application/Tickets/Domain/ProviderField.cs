using System.Text.Json.Nodes;

namespace Deskizr.Application.Tickets.Domain;

/// <summary>
/// A property of a provider's configuration (<c>Delivery/SmtpDeliveryProviderConfiguration.cs</c>, <c>Delivery/SendGridDeliveryProviderConfiguration.cs</c>):
/// its name, its input, whether it is required, the resource names of its label, prompt and help, and its value in a new configuration.
/// </summary>
public sealed record ProviderField(string Name, ProviderFieldType Type, bool Required, string LabelKey, string? PromptKey, string? DescriptionKey, JsonNode? Default = null);
