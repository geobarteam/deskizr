using Deskizr.Host.TicketDesk.Client.Shared;
using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Home;

public sealed class HomeViewModel(TicketDeskSettings settings, IHomeServiceDelegate home, NavigationManager navigation) : IHomeViewModel
{
    /// <summary>The ticket center's address, where the original's home sends a visitor when the home page is off.</summary>
    public const string TicketCenter = "/tickets";

    public bool ShowHome => settings.HomeEnabled;

    public bool OnAzureAppService { get; private set; }

    public bool Failed { get; private set; }

    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        if (!settings.HomeEnabled)
        {
            navigation.NavigateTo(TicketCenter, replace: true);
            return;
        }

        var hosting = await home.GetHostingAsync(cancellationToken);
        Failed = hosting.Value is null;
        OnAzureAppService = hosting.Value?.OnAzureAppService == true;
    }
}
