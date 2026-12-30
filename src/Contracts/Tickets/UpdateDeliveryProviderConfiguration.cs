namespace Deskizr.Contracts.Tickets;

/// <summary>The API's own command (roadmap item P-023): a delivery provider's configuration saved.</summary>
public sealed record UpdateDeliveryProviderConfiguration(string Kind, DeliveryProviderForm Form);
