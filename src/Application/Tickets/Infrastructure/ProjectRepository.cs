using Deskizr.Application.Shared.Infrastructure;
using Deskizr.Application.Tickets.Domain;
using Microsoft.EntityFrameworkCore;

namespace Deskizr.Application.Tickets.Infrastructure;

/// <summary>The projects on the data store.</summary>
public sealed class ProjectRepository(DataStore store) : IProjectRepository
{
    public Task<bool> ExistsAsync(int projectId, CancellationToken cancellationToken) =>
        store.Set<Project>().AnyAsync(project => project.ProjectId == projectId, cancellationToken);

    public Task<Project?> FindAsync(int projectId, CancellationToken cancellationToken) =>
        store.Set<Project>().SingleOrDefaultAsync(project => project.ProjectId == projectId, cancellationToken);

    public Task<int> CountAsync(CancellationToken cancellationToken) => store.Set<Project>().CountAsync(cancellationToken);

    public async Task<IReadOnlyList<Ticket>> TicketsOfAsync(int projectId, CancellationToken cancellationToken) =>
        await store.Set<Ticket>().Include(ticket => ticket.TicketSubscribers).Where(ticket => ticket.ProjectId == projectId).ToListAsync(cancellationToken);

    public void Add(Project project) => store.Add(project);

    public void Remove(Project project) => store.Remove(project);
}
