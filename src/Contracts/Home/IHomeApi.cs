using Refit;

namespace Deskizr.Contracts.Home;

/// <summary>The home page's API, public: the route equals the controller's.</summary>
public interface IHomeApi
{
    [Get("/api/home/hosting")]
    Task<HostingDto> GetHostingAsync(CancellationToken cancellationToken);
}
