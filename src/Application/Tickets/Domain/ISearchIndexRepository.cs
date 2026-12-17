namespace Deskizr.Application.Tickets.Domain;

/// <summary>The tickets as the index takes them, read from the data store.</summary>
public interface ISearchIndexRepository
{
    /// <summary>The tickets of the numbers with their events; every ticket when <paramref name="ticketIds"/> is null.</summary>
    Task<IReadOnlyList<SearchIndexItem>> ItemsAsync(IReadOnlyCollection<int>? ticketIds, CancellationToken cancellationToken);
}
