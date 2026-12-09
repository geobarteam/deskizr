using Refit;

namespace Deskizr.Contracts.Home;

/// <summary>Where the API runs: on an Azure App Service or not (the original's home page reads WEBSITE_SITE_NAME on its server).</summary>
public sealed record HostingDto(bool OnAzureAppService);

/// <summary>The home page's API, public: the route equals the controller's.</summary>
public interface IHomeApi
{
    [Get("/api/home/hosting")]
    Task<HostingDto> GetHostingAsync(CancellationToken cancellationToken);
}
