namespace Deskizr.Contracts.Tickets;

/// <summary>The API's own command (roadmap item P-023): the push notification settings saved.</summary>
public sealed record UpdateNotificationSettings(NotificationSettingsForm Settings, bool DemoMode);
