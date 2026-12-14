using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Domain;
using Deskizr.Contracts.Tickets;
using LanguageExt;
using Microsoft.EntityFrameworkCore;

namespace Deskizr.Application.Tickets.Queries.GetProjects;

/// <summary>Every project with its number of tickets (roadmap item P-018).</summary>
public interface IGetProjectsQuery
{
    Task<Either<Error, ProjectListItemDto[]>> Execute(Contracts.Tickets.GetProjects query, CancellationToken cancellationToken);
}

/// <summary>The original's <c>ProjectSettingsController.Index</c>: the projects in the table's order, by id, each with its tickets counted.</summary>
public sealed class GetProjectsQuery(IReadOnlyDataStore store) : IGetProjectsQuery
{
    public async Task<Either<Error, ProjectListItemDto[]>> Execute(Contracts.Tickets.GetProjects query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var tickets = store.Query<Ticket>();
        return await store.Query<Project>()
            .OrderBy(project => project.ProjectId)
            .Select(project => new ProjectListItemDto(
                project.ProjectId,
                project.ProjectName,
                project.ProjectDescription,
                tickets.Count(ticket => ticket.ProjectId == project.ProjectId)))
            .ToArrayAsync(cancellationToken);
    }
}
