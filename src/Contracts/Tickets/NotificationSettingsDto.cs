namespace Deskizr.Contracts.Tickets;

/// <summary>
/// The push notification settings page: in demo mode only its alert; otherwise the stored settings, the site root URL stored (empty when
/// none is) and the delivery providers.
/// </summary>
public sealed record NotificationSettingsDto(bool DemoMode, NotificationSettingsForm Settings, DeliveryProviderDto[] Providers);
