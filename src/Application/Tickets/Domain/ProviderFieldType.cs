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
