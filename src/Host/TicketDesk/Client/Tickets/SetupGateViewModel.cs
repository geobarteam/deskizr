namespace Deskizr.Host.TicketDesk.Client.Tickets;

public sealed class SetupGateViewModel(IFirstRunSetupServiceDelegate setup) : ISetupGateViewModel
{
    private bool _ready;

    public async Task<bool> NeedsSetupAsync(CancellationToken cancellationToken)
    {
        if (_ready)
        {
            return false;
        }

        var state = await setup.GetStateAsync(cancellationToken);
        _ready = state.Value is { NeedsSetup: false };
        return state.Value is { NeedsSetup: true };
    }
}
