namespace Deskizr.Application.Tickets.Domain;

/// <summary>
/// A ticket as the search index takes it (roadmap item P-016; <c>TicketDesk.Search.Common/SearchIndexItem.cs</c>): its number and
/// project, title, details, tags and the comments of its events.
/// </summary>
public sealed record SearchIndexItem(int Id, int ProjectId, string Title, string Details, string[] Tags, string[] Events);

/// <summary>The search's rules (roadmap item P-016).</summary>
public static class TicketSearch
{
    /// <summary>The most tickets a search answers (<c>LuceneSearchLocatorProvider</c>'s collector of 20).</summary>
    public const int MaxResults = 20;

    /// <summary>The details a result shows before they are cut (<c>Views/Search/Index.cshtml:96</c>).</summary>
    private const int DetailsLength = 100;

    /// <summary>
    /// A ticket as the index takes it (<c>TicketExtensions.ToSeachIndexItems</c>, <c>TicketExtensions.cs:34-48</c>): its tags from its tag
    /// list, and the comments of its events that have one.
    /// </summary>
    public static SearchIndexItem IndexItem(Ticket ticket)
    {
        ArgumentNullException.ThrowIfNull(ticket);
        return new SearchIndexItem(
            ticket.TicketId,
            ticket.ProjectId,
            ticket.Title,
            ticket.Details,
            string.IsNullOrEmpty(ticket.TagList) ? [] : ticket.TagList.Split(','),
            [.. ticket.TicketEvents.Where(ticketEvent => !string.IsNullOrEmpty(ticketEvent.Comment)).Select(ticketEvent => ticketEvent.Comment!)]);
    }

    /// <summary>
    /// A result's details as the search page writes them (<c>Views/Search/Index.cshtml:92-98</c>): the details' HTML without its tags, and
    /// when longer than 100 characters its first 100, a blank line and "...".
    /// </summary>
    public static string DetailsText(string html)
    {
        var text = s_markup.Replace(html, string.Empty);
        return text.Length > DetailsLength ? string.Concat(text.AsSpan(0, DetailsLength), "\n\n...") : text;
    }

    /// <summary>The view's <c>&lt;(.|\n)*?&gt;</c>: a tag, over lines too (a plain expression: a generated one puts its types outside the module's folders, BR-5).</summary>
    private static readonly System.Text.RegularExpressions.Regex s_markup = new("<(.|\n)*?>", System.Text.RegularExpressions.RegexOptions.None, TimeSpan.FromSeconds(1));
}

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

/// <summary>The tickets saved, for the index to take them after the save (DEV-13: the API's background queue).</summary>
public interface ISearchIndexQueueGateway
{
    /// <summary>Queues the tickets for the index.</summary>
    void Enqueue(IReadOnlyCollection<int> ticketIds);
}

/// <summary>The tickets as the index takes them, read from the data store.</summary>
public interface ISearchIndexRepository
{
    /// <summary>The tickets of the numbers with their events; every ticket when <paramref name="ticketIds"/> is null.</summary>
    Task<IReadOnlyList<SearchIndexItem>> ItemsAsync(IReadOnlyCollection<int>? ticketIds, CancellationToken cancellationToken);
}

/// <summary>Where the API keeps its search index: its data folder (roadmap Q-5).</summary>
public sealed record SearchIndexSetting(string Path)
{
    /// <summary>The folder the setting names, else <c>App_Data/ticketdesk-searchindex</c> under the content root.</summary>
    public static SearchIndexSetting From(string? configured, string contentRoot) =>
        new(string.IsNullOrEmpty(configured) ? System.IO.Path.Combine(contentRoot, "App_Data", "ticketdesk-searchindex") : configured);
}
