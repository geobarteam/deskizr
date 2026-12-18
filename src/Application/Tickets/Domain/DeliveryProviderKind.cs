namespace Deskizr.Application.Tickets.Domain;

/// <summary>The delivery providers of the original (<c>TicketDesk.PushNotifications/Delivery/</c>), by the type name its settings store.</summary>
public enum DeliveryProviderKind
{
    Smtp,
    SendGrid,
}
