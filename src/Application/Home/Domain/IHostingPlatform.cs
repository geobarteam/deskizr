namespace Deskizr.Application.Home.Domain;

/// <summary>
/// The platform the API runs on, as the host knows it (BR-7): the original's home page congratulates the visitor when its
/// server runs on Azure, which it reads from the App Service's WEBSITE_SITE_NAME (<c>TicketDesk.Web.Client/Views/Home/Index.cshtml:30-35</c>).
/// </summary>
public interface IHostingPlatform
{
    bool OnAzureAppService { get; }
}
