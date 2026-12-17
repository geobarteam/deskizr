namespace Deskizr.Contracts.Tickets;

/// <summary>
/// A field of a provider's configuration form (the original's <c>Views/PushNotificationSettings/ConfigureDeliveryProvider.cshtml:55-88</c>):
/// its name, label, input type (<c>text</c>, <c>number</c>, <c>password</c>, <c>email</c> or <c>checkbox</c>), its value as stored (never a
/// secret's, DEV-19), the prompt of a checkbox and the help text.
/// </summary>
public sealed record DeliveryProviderFieldDto(string Name, string Label, string Type, string? Value, string? Prompt, string? Description);
