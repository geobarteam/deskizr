namespace Deskizr.Contracts.Tickets;

/// <summary>
/// The events one save added, for the notification queue (roadmap item P-021, the original's <c>TdDomainContext.NotificationsCreated</c>
/// and <c>TicketsCreated</c>): every event the save added, and the create events of the tickets it created, with the culture of the request
/// that saved them, which the original's background work carries on.
/// </summary>
public sealed record QueueTicketNotifications(int[] EventIds, int[] NewTicketEventIds, string Culture);

/// <summary>The push notification settings the API reads at its start, stored with their defaults when none are (roadmap item P-021).</summary>
public sealed record EnsurePushNotificationSettings;

/// <summary>One round of the delivery (roadmap item P-022): every queued notification due sent, one after the other.</summary>
public sealed record DeliverNotifications;

/// <summary>
/// A round of the delivery: whether the push notification settings say on, the delivery interval they name, and how many items the round
/// delivered or settled.
/// </summary>
public sealed record DeliveryRoundDto(bool IsEnabled, int DeliveryIntervalMinutes, int Delivered);

/// <summary>The delivery's schedule as the push notification settings name it (roadmap item P-022).</summary>
public sealed record GetDeliverySchedule;

/// <summary>Whether the push notification settings say on, and their delivery interval.</summary>
public sealed record DeliveryScheduleDto(bool IsEnabled, int DeliveryIntervalMinutes);

/// <summary>What the start of the notification queue needs of the push notification settings: on or off, and the new ticket broadcast.</summary>
public sealed record PushNotificationSettingsDto(bool IsEnabled, bool IsBroadcastEnabled, bool BroadcastToCustomAddress, string? CustomAddress, string? CustomDisplayName);
