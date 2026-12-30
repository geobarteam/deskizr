namespace Deskizr.Contracts.Home;

/// <summary>Where the API runs: on an Azure App Service or not (the original's home page reads WEBSITE_SITE_NAME on its server).</summary>
public sealed record HostingDto(bool OnAzureAppService);
