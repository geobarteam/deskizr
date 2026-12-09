using Deskizr.Application.Home.Domain;

namespace Deskizr.Host.TicketDesk.Api.Hosting;

/// <summary>
/// The API runs on an Azure App Service when the platform sets WEBSITE_SITE_NAME, the variable the original's home page reads
/// (<c>TicketDesk.Web.Client/Views/Home/Index.cshtml:30</c>). It is read through configuration, which holds the environment.
/// </summary>
public sealed class AppServicePlatform(IConfiguration configuration) : IHostingPlatform
{
    public const string SiteNameKey = "WEBSITE_SITE_NAME";

    public bool OnAzureAppService => !string.IsNullOrEmpty(configuration[SiteNameKey]);
}
