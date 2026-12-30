using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Tickets.Pages;

public sealed partial class ConfigureDeliveryProviderPage
{
    [Inject]
    private IConfigureDeliveryProviderViewModel ViewModel { get; set; } = default!;

    /// <summary>The provider's type name, as the original's Configure link carries it.</summary>
    [SupplyParameterFromQuery(Name = "providerAssemblyQualifiedName")]
    public string? ProviderAssemblyQualifiedName { get; set; }

    protected override Task OnInitializedAsync() => ViewModel.LoadAsync(ProviderAssemblyQualifiedName);

    private bool IsChecked(string name) => ViewModel.Values.GetValueOrDefault(name) == "true";

    private void SetChecked(string name, ChangeEventArgs args) => ViewModel.Values[name] = args.Value is true ? "true" : "false";
}
