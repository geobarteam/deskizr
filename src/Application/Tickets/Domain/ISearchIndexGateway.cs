namespace Deskizr.Application.Tickets.Domain;

/// <summary>
/// The search index (roadmap item P-016, DEV-12; the original's <c>LuceneIndexProvider</c> and <c>LuceneSearchLocatorProvider</c>): the
/// tickets indexed by their fields, searched by a query over them.
/// </summary>
public interface ISearchIndexGateway
{
    /// <summary>Adds the tickets to the index, each in place of its earlier entry.</summary>
    void Update(IReadOnlyCollection<SearchIndexItem> items);

    /// <summary>Empties the index and adds the tickets.</summary>
    void Rebuild(IReadOnlyCollection<SearchIndexItem> items);

    /// <summary>
    /// Removes every entry (roadmap item P-017): until the next <see cref="Update"/> or <see cref="Rebuild"/> a search fails, as the
    /// original's searcher finds no index files once they are deleted (<c>LuceneSearchLocatorProvider.cs:41</c>).
    /// </summary>
    void Remove();

    /// <summary>
    /// The numbers of the tickets the query finds, best match first, at most <see cref="TicketSearch.MaxResults"/>; only the project's when
    /// <paramref name="projectId"/> is not 0.
    /// </summary>
    IReadOnlyList<int> Search(string query, int projectId);
}
