namespace Deskizr.Contracts.Tickets;

/// <summary>A delivery provider of the list: the type name the original stores, its kind (<c>smtp</c> or <c>sendgrid</c>), its name and whether it is on.</summary>
public sealed record DeliveryProviderDto(string ProviderAssemblyQualifiedName, string Kind, string Name, bool IsEnabled);
