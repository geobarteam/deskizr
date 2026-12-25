namespace Deskizr.Contracts.Tickets;

/// <summary>A delivery provider's configuration page: its type name, its name, whether it is on, and its fields in their order.</summary>
public sealed record DeliveryProviderConfigurationDto(string ProviderAssemblyQualifiedName, string Name, bool IsEnabled, DeliveryProviderFieldDto[] Fields);
