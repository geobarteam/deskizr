using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client.Shared.Services;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>The push notification settings' calls to the API (roadmap item P-023), answering a result in place of an exception.</summary>
public interface INotificationSettingsServiceDelegate
{
    Task<ServiceResult<NotificationSettingsDto>> GetAsync(CancellationToken cancellationToken);

    Task<ServiceResult<NotificationSettingsDto>> UpdateAsync(NotificationSettingsForm settings, CancellationToken cancellationToken);

    Task<ServiceResult<DeliveryProviderConfigurationDto>> GetProviderAsync(string kind, CancellationToken cancellationToken);

    /// <summary>The API's refusal, each message with its field; none when the configuration was saved.</summary>
    Task<IReadOnlyList<KeyValuePair<string, string>>> UpdateProviderAsync(string kind, DeliveryProviderForm form, CancellationToken cancellationToken);
}
