namespace Deskizr.Contracts.Users;

/// <summary>A subscriber's notification settings (roadmap item P-021): a user's id, or the new ticket broadcast's.</summary>
public sealed record GetNotificationSubscriber(string SubscriberId);

/// <summary>Whether a subscriber's notifications are on, and the ids of their destinations.</summary>
public sealed record NotificationSubscriberDto(string SubscriberId, bool IsEnabled, int[] DestinationIds);

/// <summary>
/// The new ticket broadcast's destinations made to follow the settings at the API's start (roadmap item P-021): the custom address, or
/// every help desk user and administrator.
/// </summary>
public sealed record EnsureBroadcastDestinations(bool IsBroadcastEnabled, bool ToCustomAddress, string? Address, string? DisplayName);
