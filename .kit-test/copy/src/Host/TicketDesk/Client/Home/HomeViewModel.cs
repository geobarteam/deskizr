using Deskizr.Host.TicketDesk.Client.Shared;
using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Home;

/// <summary>
/// The home page (the original's <c>HomeController.Index</c> and <c>Views/Home/Index.cshtml</c>): shown when the home page is on,
/// otherwise the ticket center in its place, as the original's permanent redirect does; the Azure greeting when the API runs on
/// an Azure App Service; and the error page's content when the API fails (DEV-3).
/// </summary>
public interface IHomeViewModel
{
    /// <summary>True when the home page is shown; false when the visitor is sent to the ticket center.</summary>
    bool ShowHome { get; }

    bool OnAzureAppService { get; }

    /// <summary>True when the API failed: the page shows the error page's content in place of its own (DEV-3).</summary>
    bool Failed { get; }

    Task LoadAsync(CancellationToken cancellationToken);
}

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
