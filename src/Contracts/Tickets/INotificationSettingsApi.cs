using Refit;

namespace Deskizr.Contracts.Tickets;

/// <summary>
/// The push notification settings' API for administrators (roadmap item P-023; the original's <c>PushNotificationSettingsController</c>),
/// its forms posted as JSON (DEV-7): the routes equal the controller's.
/// </summary>
public interface INotificationSettingsApi
{
    [Get("/api/admin/push-notification-settings")]
    Task<NotificationSettingsDto> GetAsync(CancellationToken cancellationToken);

    /// <summary>The settings saved; the page again, as the original shows it after its post.</summary>
    [Post("/api/admin/push-notification-settings")]
    Task<NotificationSettingsDto> UpdateAsync([Body] NotificationSettingsForm settings, CancellationToken cancellationToken);

    [Get("/api/admin/push-notification-settings/providers/{kind}")]
    Task<DeliveryProviderConfigurationDto> GetProviderAsync(string kind, CancellationToken cancellationToken);

    [Post("/api/admin/push-notification-settings/providers/{kind}")]
    Task UpdateProviderAsync(string kind, [Body] DeliveryProviderForm form, CancellationToken cancellationToken);
}
