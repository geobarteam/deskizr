namespace Deskizr.Application.Users.Domain;

/// <summary>A place a user's notifications go (<c>notifications.PushNotificationDestinations</c>).</summary>
public sealed class NotificationDestination
{
    public int DestinationId { get; set; }

    public string? SubscriberName { get; set; }

    public string? DestinationAddress { get; set; }

    public string? DestinationType { get; set; }

    public string? SubscriberId { get; set; }
}
