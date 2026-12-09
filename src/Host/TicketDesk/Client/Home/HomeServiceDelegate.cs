using Deskizr.Contracts.Home;
using Deskizr.Host.TicketDesk.Client.Shared.Services;

namespace Deskizr.Host.TicketDesk.Client.Home;

/// <summary>The home page's calls to the API, each answering a result in place of an exception.</summary>
public interface IHomeServiceDelegate
{
    Task<ServiceResult<HostingDto>> GetHostingAsync(CancellationToken cancellationToken);
}

public sealed class HomeServiceDelegate(IHomeApi api) : IHomeServiceDelegate
{
    public Task<ServiceResult<HostingDto>> GetHostingAsync(CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.GetHostingAsync(cancellationToken));
}
