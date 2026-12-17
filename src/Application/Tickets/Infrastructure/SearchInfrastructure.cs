using System.Globalization;
using System.Threading.Channels;
using Deskizr.Application.Shared.Infrastructure;
using Deskizr.Application.Tickets.Domain;
using Lucene.Net.Analysis.Standard;
using Lucene.Net.Documents;
using Lucene.Net.Index;
using Lucene.Net.QueryParsers.Classic;
using Lucene.Net.Search;
using Lucene.Net.Store;
using Lucene.Net.Util;
using Microsoft.EntityFrameworkCore;

namespace Deskizr.Application.Tickets.Infrastructure;

/// <summary>
/// The search index of the API's life (roadmap item P-016, DEV-12): Lucene.Net 4.8 in the folder the setting names (roadmap Q-5), one
/// writer for every request, as the original keeps one (<c>TicketDesk.Search.Lucene/LuceneSearchConnector.cs</c>). The original removes a
/// lock it finds, for Lucene 3's lock file that a crashed process left behind; Lucene 4.8's native lock is released by the system when its
/// process ends, so a lock found here belongs to a live writer, which is never taken over. Registered once, for the API's life
/// (ApplicationRegistration).
/// </summary>
public sealed class LuceneSearchIndex : IDisposable
{
    private const LuceneVersion Version = LuceneVersion.LUCENE_48;

    /// <summary>The fields a query searches (<c>LuceneSearchLocatorProvider.cs:43</c>).</summary>
    private static readonly string[] s_searchedFields = ["id", "title", "details", "tags", "events"];

    private readonly FSDirectory _directory;
    private readonly StandardAnalyzer _analyzer = new(Version);
    private readonly IndexWriter _writer;

    /// <summary>Removed and not yet written again (roadmap item P-017).</summary>
    private volatile bool _removed;

    public LuceneSearchIndex(SearchIndexSetting setting)
    {
        ArgumentNullException.ThrowIfNull(setting);
        _directory = FSDirectory.Open(new DirectoryInfo(setting.Path));
        _writer = new IndexWriter(_directory, new IndexWriterConfig(Version, _analyzer) { OpenMode = OpenMode.CREATE_OR_APPEND });
        _writer.Commit();
    }

    /// <summary>Each ticket in place of its earlier entry (<c>LuceneIndexProvider.UpdateIndexForItem</c>), then committed.</summary>
    public void Update(IEnumerable<SearchIndexItem> items)
    {
        foreach (var item in items)
        {
            _writer.UpdateDocument(new Term("id", item.Id.ToString(CultureInfo.InvariantCulture)), Document(item));
        }

        _writer.Commit();
        _removed = false;
    }

    /// <summary>Every entry removed and committed; a search fails until the next update or rebuild (roadmap item P-017).</summary>
    public void Remove()
    {
        _writer.DeleteAll();
        _writer.Commit();
        _removed = true;
    }

    /// <summary>Every entry removed, the tickets added, then committed.</summary>
    public void Rebuild(IEnumerable<SearchIndexItem> items)
    {
        _writer.DeleteAll();
        Update(items);
    }

    /// <summary>
    /// The query parsed over the searched fields by the analyzer that indexed them, only the project's entries when it is not 0, the 20
    /// best first (<c>LuceneSearchLocatorProvider.SearchAsync</c>); a new reader each time, which sees every commit.
    /// </summary>
    public IReadOnlyList<int> Search(string query, int projectId)
    {
        if (_removed)
        {
            throw new InvalidOperationException("The search index was removed: populate it first.");
        }

        using var reader = DirectoryReader.Open(_writer, applyAllDeletes: true);
        var searcher = new IndexSearcher(reader);
        var parsed = new MultiFieldQueryParser(Version, s_searchedFields, _analyzer).Parse(query);
        var filter = projectId == 0 ? null : new QueryWrapperFilter(new TermQuery(new Term("projectid", projectId.ToString(CultureInfo.InvariantCulture))));
        return [.. searcher.Search(parsed, filter, TicketSearch.MaxResults).ScoreDocs
            .Select(found => int.Parse(searcher.Doc(found.Doc).Get("id", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture))];
    }

    public void Dispose()
    {
        _writer.Dispose();
        _analyzer.Dispose();
        _directory.Dispose();
    }

    /// <summary>
    /// A ticket's entry (<c>LuceneSearchIndexItemExtensions.ToLuceneDocument</c>): its number and project stored as they are, its title,
    /// details, tags and comments analyzed, with the original's weights where Lucene 4.8 keeps them (a field stored as it is has none).
    /// </summary>
    private static Document Document(SearchIndexItem item) =>
    [
        new StringField("id", item.Id.ToString(CultureInfo.InvariantCulture), Field.Store.YES),
        new StringField("projectid", item.ProjectId.ToString(CultureInfo.InvariantCulture), Field.Store.YES),
        new TextField("title", item.Title, Field.Store.NO) { Boost = 2F },
        new TextField("details", item.Details, Field.Store.NO),
        new TextField("tags", string.Join(' ', item.Tags), Field.Store.NO) { Boost = 2.5F },
        new TextField("events", string.Join(' ', item.Events), Field.Store.NO) { Boost = 0.75F },
    ];
}

/// <summary>The tickets saved and not yet indexed, for the API's life (DEV-13): the hosted service of the API reads them.</summary>
public sealed class SavedTicketsChannel
{
    private readonly Channel<int[]> _saved = Channel.CreateUnbounded<int[]>();

    public ChannelReader<int[]> Reader => _saved.Reader;

    public void Add(int[] ticketIds) => _saved.Writer.TryWrite(ticketIds);
}

public sealed class LuceneSearchIndexGateway(LuceneSearchIndex index) : ISearchIndexGateway
{
    public void Update(IReadOnlyCollection<SearchIndexItem> items) => index.Update(items);

    public void Rebuild(IReadOnlyCollection<SearchIndexItem> items) => index.Rebuild(items);

    public void Remove() => index.Remove();

    public IReadOnlyList<int> Search(string query, int projectId) => index.Search(query, projectId);
}

public sealed class SavedTicketsChannelGateway(SavedTicketsChannel queue) : ISearchIndexQueueGateway
{
    public void Enqueue(IReadOnlyCollection<int> ticketIds) => queue.Add([.. ticketIds]);
}

public sealed class SearchIndexRepository(DataStore store) : ISearchIndexRepository
{
    public async Task<IReadOnlyList<SearchIndexItem>> ItemsAsync(IReadOnlyCollection<int>? ticketIds, CancellationToken cancellationToken)
    {
        var tickets = store.Set<Ticket>().AsNoTracking().Include(ticket => ticket.TicketEvents).AsSplitQuery();
        if (ticketIds is not null)
        {
            tickets = tickets.Where(ticket => ticketIds.Contains(ticket.TicketId));
        }

        return [.. (await tickets.ToListAsync(cancellationToken)).Select(TicketSearch.IndexItem)];
    }
}
