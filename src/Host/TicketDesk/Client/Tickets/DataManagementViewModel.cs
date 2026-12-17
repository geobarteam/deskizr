using Deskizr.Host.TicketDesk.Client.Shared.Services;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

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
