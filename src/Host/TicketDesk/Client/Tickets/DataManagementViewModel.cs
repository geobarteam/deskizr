using Deskizr.Host.TicketDesk.Client.Shared.Services;
using Deskizr.Host.TicketDesk.Client.Users;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

public sealed class DataManagementViewModel(IDataManagementServiceDelegate manager, IAuthServiceDelegate auth) : IDataManagementViewModel
{
    public const string NotInDemoMode = "The demo data can be created only in demo mode.";

    public bool DemoMode { get; private set; }

    public bool DemoDataRemoved { get; private set; }

    public bool DemoDataCreated { get; private set; }

    public string? Refusal { get; private set; }

    public async Task LoadAsync(CancellationToken cancellationToken) => DemoMode = await auth.IsDemoModeAsync(cancellationToken);

    public async Task RemoveDemoDataAsync()
    {
        DemoDataRemoved = DemoDataCreated = false;
        Refusal = null;
        Done(await manager.RemoveDemoDataAsync(CancellationToken.None));
        DemoDataRemoved = true;
    }

    public async Task CreateDemoDataAsync()
    {
        DemoDataRemoved = DemoDataCreated = false;
        Refusal = null;
        var result = await manager.CreateDemoDataAsync(CancellationToken.None);
        Done(result);
        DemoDataCreated = result.Value;
        Refusal = result.Value ? null : NotInDemoMode;
    }

    private static void Done(ServiceResult<bool> result)
    {
        if (result.Error is not null)
        {
            throw new InvalidOperationException(result.Error);
        }
    }
}
