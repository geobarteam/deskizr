using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client.Shared.Services;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>The demo data management's calls to the API (roadmap item P-025), answering a result in place of an exception.</summary>
public interface IDataManagementServiceDelegate
{
    /// <summary>All data removed but the signed-in administrator.</summary>
    Task<ServiceResult<bool>> RemoveDemoDataAsync(CancellationToken cancellationToken);

    /// <summary>The demo data set up again.</summary>
    Task<ServiceResult<bool>> CreateDemoDataAsync(CancellationToken cancellationToken);
}

public sealed class DataManagementServiceDelegate(IDataManagementApi api) : IDataManagementServiceDelegate
{
    public Task<ServiceResult<bool>> RemoveDemoDataAsync(CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.RemoveDemoDataAsync(cancellationToken));

    public Task<ServiceResult<bool>> CreateDemoDataAsync(CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.CreateDemoDataAsync(cancellationToken));
}

/// <summary>
/// The demo data page (roadmap item P-025; the original's <c>DataManagementController</c> and <c>Views/DataManagement/Demo.cshtml</c>): each
/// action asked of the API, then its outcome alone, as the original renders the page again for each action. A failure of the API shows the
/// error page, as the original's failing action does.
/// </summary>
public interface IDataManagementViewModel
{
    /// <summary>All data was removed by the last action: "Removed".</summary>
    bool DemoDataRemoved { get; }

    /// <summary>The demo data was created by the last action: "Created".</summary>
    bool DemoDataCreated { get; }

    Task RemoveDemoDataAsync();

    Task CreateDemoDataAsync();
}

public sealed class DataManagementViewModel(IDataManagementServiceDelegate manager) : IDataManagementViewModel
{
    public bool DemoDataRemoved { get; private set; }

    public bool DemoDataCreated { get; private set; }

    public async Task RemoveDemoDataAsync()
    {
        DemoDataRemoved = DemoDataCreated = false;
        Done(await manager.RemoveDemoDataAsync(CancellationToken.None));
        DemoDataRemoved = true;
    }

    public async Task CreateDemoDataAsync()
    {
        DemoDataRemoved = DemoDataCreated = false;
        Done(await manager.CreateDemoDataAsync(CancellationToken.None));
        DemoDataCreated = true;
    }

    private static void Done(ServiceResult<bool> result)
    {
        if (result.Error is not null)
        {
            throw new InvalidOperationException(result.Error);
        }
    }
}
