using Deskizr.Contracts.Tickets;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>
/// The push notification settings page (the original's <c>PushNotificationSettingsController.Index</c> and <c>Views/PushNotificationSettings/Index.cshtml</c>):
/// in demo mode only its alert; otherwise the stored settings, the delivery providers with their Configure links, and the site root URL,
/// the current one when none is stored. A save checks the site root URL as the page's script does, sends the form and shows the page again
/// with "Settings saved!", and the warning when notifications are on with no provider enabled. Settings the API cannot give or save show the
/// error page, as the original's failing action does.
/// </summary>
public interface INotificationSettingsViewModel
{
    NotificationSettingsForm Model { get; }

    bool Loaded { get; }

    bool DemoMode { get; }

    bool Saved { get; }

    /// <summary>The page's notifications are on and no provider is enabled (<c>Index.cshtml:98-101</c>).</summary>
    bool ProviderRequired { get; }

    IReadOnlyList<DeliveryProviderDto> Providers { get; }

    /// <summary>The site root URL's message, null while it is a URL.</summary>
    string? SiteRootUrlError { get; }

    Task LoadAsync();

    /// <summary>The current root URL in the site root URL's place (<c>Index.cshtml:29-31</c>).</summary>
    void UseCurrentUrl();

    /// <summary>The form sent when <paramref name="formValid"/> and its site root URL is a URL.</summary>
    Task SubmitAsync(bool formValid);
}
