using System.Text.Json.Nodes;

namespace Deskizr.Application.Tickets.Domain;

/// <summary>A delivery provider as the settings store it: its type, whether it is on, and its configuration as stored (null for none).</summary>
public sealed record DeliveryProviderState(DeliveryProviderType Type, bool IsEnabled, JsonObject? Configuration);
