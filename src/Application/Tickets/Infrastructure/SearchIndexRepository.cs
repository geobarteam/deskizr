using Deskizr.Application.Shared.Infrastructure;
using Deskizr.Application.Tickets.Domain;
using Microsoft.EntityFrameworkCore;

namespace Deskizr.Application.Tickets.Infrastructure;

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
