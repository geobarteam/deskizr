using Deskizr.Application.Tickets.Domain;

namespace Deskizr.Application.Tickets.Infrastructure;

public sealed class LuceneSearchIndexGateway(LuceneSearchIndex index) : ISearchIndexGateway
{
    public void Update(IReadOnlyCollection<SearchIndexItem> items) => index.Update(items);

    public void Rebuild(IReadOnlyCollection<SearchIndexItem> items) => index.Rebuild(items);

    public void Remove() => index.Remove();

    public IReadOnlyList<int> Search(string query, int projectId) => index.Search(query, projectId);
}
