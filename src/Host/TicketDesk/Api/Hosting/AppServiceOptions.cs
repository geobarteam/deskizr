namespace Deskizr.Host.TicketDesk.Api.Hosting;

/// <summary>
/// What the App Service platform sets in the API's environment (coding rule C-9), bound at start in <c>Program.cs</c> from the root of the
/// configuration, which holds the environment.
/// </summary>
public sealed class AppServiceOptions
{
    /// <summary><c>WEBSITE_SITE_NAME</c>: the App Service's name, not set anywhere else.</summary>
    [ConfigurationKeyName(AppServicePlatform.SiteNameKey)]
    public string? SiteName { get; set; }
}
