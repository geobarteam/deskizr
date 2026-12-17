using Deskizr.Host.TicketDesk.Client.Shared.Services;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

public sealed class SearchManagerViewModel(ISearchManagerServiceDelegate manager) : ISearchManagerViewModel
{
    public bool IndexRemoved { get; private set; }

    public bool IndexPopulated { get; private set; }

    public async Task RemoveIndexAsync()
    {
        IndexRemoved = IndexPopulated = false;
        Done(await manager.RemoveIndexAsync(CancellationToken.None));
        IndexRemoved = true;
    }

    public async Task PopulateIndexAsync()
    {
        IndexRemoved = IndexPopulated = false;
        Done(await manager.PopulateIndexAsync(CancellationToken.None));
        IndexPopulated = true;
    }

    private static void Done(ServiceResult<bool> result)
    {
        if (result.Error is not null)
        {
            throw new InvalidOperationException(result.Error);
        }
    }
}
