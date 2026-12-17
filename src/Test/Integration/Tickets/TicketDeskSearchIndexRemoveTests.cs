using Deskizr.Application.Tickets.Domain;
using Deskizr.Application.Tickets.Infrastructure;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// P-017: the index removed on a real Lucene folder. The original's remove deletes the index's folder
/// (<c>LuceneIndexManager.RemoveIndexAsync</c>), so a ticket saved afterwards writes an index that holds that ticket alone: the entries of
/// before the removal never come back (written after the code, for the mutation check).
/// </summary>
public sealed class TicketDeskSearchIndexRemoveTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "deskizr-index-" + Guid.NewGuid().ToString("N"));

    [Fact]
    [Trait("Item", "P-017")]
    public void After_a_removal_a_saved_ticket_does_not_bring_back_the_other_entries()
    {
        using (var index = new LuceneSearchIndex(new SearchIndexSetting(_folder)))
        {
            index.Update([Item(1, "printer"), Item(2, "monitor")]);
            index.Remove();
            index.Update([Item(2, "monitor")]);

            index.Search("printer", 0).ShouldBeEmpty();
            index.Search("monitor", 0).ShouldBe([2]);
        }
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private static SearchIndexItem Item(int id, string title) => new(id, 1, title, string.Empty, [], []);
}
