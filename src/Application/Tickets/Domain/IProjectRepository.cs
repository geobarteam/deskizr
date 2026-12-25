namespace Deskizr.Application.Tickets.Domain;

/// <summary>The projects on the data store, for a change that names one.</summary>
public interface IProjectRepository
{
    Task<bool> ExistsAsync(int projectId, CancellationToken cancellationToken);

    /// <summary>The project to change (roadmap item P-018), or null when it does not exist.</summary>
    Task<Project?> FindAsync(int projectId, CancellationToken cancellationToken);

    /// <summary>How many projects exist.</summary>
    Task<int> CountAsync(CancellationToken cancellationToken);

    /// <summary>The tickets of the project with their subscribers, to move to another.</summary>
    Task<IReadOnlyList<Ticket>> TicketsOfAsync(int projectId, CancellationToken cancellationToken);

    void Add(Project project);

    void Remove(Project project);
}
