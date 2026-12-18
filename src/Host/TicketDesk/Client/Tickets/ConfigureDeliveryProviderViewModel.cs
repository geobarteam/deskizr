using Deskizr.Contracts.Tickets;
using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

public sealed class ConfigureDeliveryProviderViewModel(INotificationSettingsServiceDelegate settings, NavigationManager navigation) : IConfigureDeliveryProviderViewModel
{
    private string _kind = string.Empty;

    public DeliveryProviderConfigurationDto? Page { get; private set; }

    public bool IsEnabled { get; set; }

    public Dictionary<string, string?> Values { get; } = [];

    public IReadOnlyDictionary<string, string> Errors { get; private set; } = new Dictionary<string, string>();

    public async Task LoadAsync(string? providerAssemblyQualifiedName)
    {
        _kind = providerAssemblyQualifiedName?.Split(',')[0].Trim() switch
        {
            "TicketDesk.PushNotifications.Delivery.SmtpDeliveryProvider" => "smtp",
            "TicketDesk.PushNotifications.Delivery.SendGridDeliveryProvider" => "sendgrid",
            _ => throw new InvalidOperationException("No such delivery provider."),
        };
        var result = await settings.GetProviderAsync(_kind, CancellationToken.None);
        Page = result.Error is { } error ? throw new InvalidOperationException(error) : result.Value!;
        IsEnabled = Page.IsEnabled;
        Values.Clear();
        foreach (var field in Page.Fields)
        {
            Values[field.Name] = field.Value;
        }
    }

    public async Task SubmitAsync()
    {
        var refused = await settings.UpdateProviderAsync(_kind, new DeliveryProviderForm { IsEnabled = IsEnabled, Values = new(Values) }, CancellationToken.None);
        if (refused.Count == 0)
        {
            navigation.NavigateTo("/admin/push-notification-settings");
            return;
        }

        Errors = refused.GroupBy(entry => entry.Key).ToDictionary(group => group.Key, group => group.First().Value);
    }
}
