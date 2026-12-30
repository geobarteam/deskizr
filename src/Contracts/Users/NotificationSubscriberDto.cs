namespace Deskizr.Contracts.Users;

/// <summary>Whether a subscriber's notifications are on, and the ids of their destinations.</summary>
public sealed record NotificationSubscriberDto(string SubscriberId, bool IsEnabled, int[] DestinationIds);
