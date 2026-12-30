namespace Deskizr.Application.Tickets.Domain;

/// <summary>The tickets saved, for the index to take them after the save (DEV-13: the API's background queue).</summary>
public interface ISearchIndexQueueGateway
{
    /// <summary>Queues the tickets for the index.</summary>
    void Enqueue(IReadOnlyCollection<int> ticketIds);
}
