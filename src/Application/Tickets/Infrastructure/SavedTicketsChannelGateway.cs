using Deskizr.Application.Tickets.Domain;

namespace Deskizr.Application.Tickets.Infrastructure;

public sealed class SavedTicketsChannelGateway(SavedTicketsChannel queue) : ISearchIndexQueueGateway
{
    public void Enqueue(IReadOnlyCollection<int> ticketIds) => queue.Add([.. ticketIds]);
}
