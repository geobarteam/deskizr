namespace Deskizr.Application.Tickets.Domain;

/// <summary>What the notification queue reads of the push notification settings.</summary>
public sealed record PushNotificationSettings(bool IsEnabled, AntiNoiseSettings AntiNoise, BroadcastSettings Broadcast);
