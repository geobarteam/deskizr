using Deskizr.Application.Shared.Infrastructure;
using Deskizr.Application.Tickets.Domain;
using Microsoft.EntityFrameworkCore;

namespace Deskizr.Application.Tickets.Infrastructure;

/// <summary>The tickets added (roadmap item P-011) and changed (P-012) on the data store.</summary>
public sealed class TicketRepository(DataStore store) : ITicketRepository
{
    public void Add(Ticket ticket) => store.Add(ticket);

    public Task<Ticket?> FindAsync(int ticketId, CancellationToken cancellationToken) =>
        store.Set<Ticket>()
            .Include(ticket => ticket.TicketSubscribers)
            .Include(ticket => ticket.TicketTags)
            .Include(ticket => ticket.Project)
            .AsSplitQuery()
            .SingleOrDefaultAsync(ticket => ticket.TicketId == ticketId, cancellationToken);

    public Task<string?> ProjectNameAsync(int projectId, CancellationToken cancellationToken) =>
        store.Set<Project>().Where(project => project.ProjectId == projectId).Select(project => project.ProjectName).SingleOrDefaultAsync(cancellationToken);

    public async Task<ApplicationSetting> SettingsAsync(CancellationToken cancellationToken) =>
        await store.Set<ApplicationSetting>().AsNoTracking().SingleOrDefaultAsync(setting => setting.ApplicationName == ApplicationSetting.TicketDesk, cancellationToken)
            ?? ApplicationSetting.Default();
}
