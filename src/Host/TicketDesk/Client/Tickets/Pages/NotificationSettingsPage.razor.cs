using Deskizr.Contracts.Tickets;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace Deskizr.Host.TicketDesk.Client.Tickets.Pages;

public sealed partial class NotificationSettingsPage
{
    [Inject]
    private INotificationSettingsViewModel ViewModel { get; set; } = default!;

    protected override Task OnInitializedAsync() => ViewModel.LoadAsync();

    private Task SubmitAsync(EditContext context) => ViewModel.SubmitAsync(context.Validate());

    /// <summary>The checkbox's id of a provider, by its type's short name as the original writes it (<c>ListDeliveryProviderSettings.cshtml:29</c>).</summary>
    private static string ProviderId(DeliveryProviderDto provider) => provider.ProviderAssemblyQualifiedName.Split(',')[0].Split('.')[^1];

    private static string ConfigureLink(DeliveryProviderDto provider) =>
        $"/admin/push-notification-settings/configure-provider?providerAssemblyQualifiedName={Uri.EscapeDataString(provider.ProviderAssemblyQualifiedName)}";
}
