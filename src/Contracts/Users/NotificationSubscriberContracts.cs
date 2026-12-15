namespace Deskizr.Contracts.Users;

/// <summary>A subscriber's notification settings (roadmap item P-021): a user's id, or the new ticket broadcast's.</summary>
public sealed record GetNotificationSubscriber(string SubscriberId);

/// <summary>Whether a subscriber's notifications are on, and the ids of their destinations.</summary>
public sealed record NotificationSubscriberDto(string SubscriberId, bool IsEnabled, int[] DestinationIds);

/// <summary>A notification destination by its id, for the delivery of the queued notifications (roadmap item P-022).</summary>
public sealed record GetNotificationDestination(int DestinationId);

/// <summary>A notification destination: its type (<c>email</c>), its address and the subscriber's name the mail is addressed to.</summary>
public sealed record NotificationDestinationDto(int DestinationId, string? DestinationType, string? DestinationAddress, string? SubscriberName);

/// <summary>
/// The new ticket broadcast's destinations made to follow the settings at the API's start (roadmap item P-021): the custom address, or
/// every help desk user and administrator.
/// </summary>
public sealed record EnsureBroadcastDestinations(bool IsBroadcastEnabled, bool ToCustomAddress, string? Address, string? DisplayName);
