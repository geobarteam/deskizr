namespace Deskizr.Contracts.Tickets;

/// <summary>What the start of the notification queue needs of the push notification settings: on or off, and the new ticket broadcast.</summary>
public sealed record PushNotificationSettingsDto(bool IsEnabled, bool IsBroadcastEnabled, bool BroadcastToCustomAddress, string? CustomAddress, string? CustomDisplayName);
