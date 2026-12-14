using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Domain;
using Deskizr.Contracts.Tickets;
using LanguageExt;
using Microsoft.EntityFrameworkCore;

namespace Deskizr.Application.Tickets.Queries.GetProjectEdit;

/// <summary>A project's edit page (roadmap item P-018).</summary>
public interface IGetProjectEditQuery
{
    Task<Either<Error, ProjectEditDto>> Execute(Contracts.Tickets.GetProjectEdit query, CancellationToken cancellationToken);
}

/// <summary>
/// The original's <c>ProjectSettingsController.Edit</c> and <c>AddViewDataForEdit</c>: the project, or none when it does not exist; the
/// delete while more than one project exists; the other projects, by id, to move the tickets to.
/// </summary>
public sealed class GetProjectEditQuery(IReadOnlyDataStore store) : IGetProjectEditQuery
{
    public async Task<Either<Error, ProjectEditDto>> Execute(Contracts.Tickets.GetProjectEdit query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var projects = await store.Query<Project>().OrderBy(project => project.ProjectId).ToListAsync(cancellationToken);
        var project = projects.SingleOrDefault(project => project.ProjectId == query.ProjectId);
        return new ProjectEditDto(
            project is null ? null : new ProjectDetailsDto(project.ProjectId, project.ProjectName, project.ProjectDescription),
            projects.Count > 1,
            [.. projects.Where(other => other.ProjectId != query.ProjectId).Select(other => new ProjectMenuItemDto(other.ProjectId, other.ProjectName))]);
    }
}
