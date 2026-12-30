using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client.Shared.Services;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

public sealed class NotificationSettingsServiceDelegate(INotificationSettingsApi api) : INotificationSettingsServiceDelegate
{
    public Task<ServiceResult<NotificationSettingsDto>> GetAsync(CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.GetAsync(cancellationToken));

    public Task<ServiceResult<NotificationSettingsDto>> UpdateAsync(NotificationSettingsForm settings, CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.UpdateAsync(settings, cancellationToken));

    public Task<ServiceResult<DeliveryProviderConfigurationDto>> GetProviderAsync(string kind, CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.GetProviderAsync(kind, cancellationToken));

    public Task<IReadOnlyList<KeyValuePair<string, string>>> UpdateProviderAsync(string kind, DeliveryProviderForm form, CancellationToken cancellationToken) =>
        ServiceCalls.FieldRefusalAsync(() => api.UpdateProviderAsync(kind, form, cancellationToken));
}
