using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Domain;
using Deskizr.Contracts.Tickets;
using LanguageExt;
using Microsoft.EntityFrameworkCore;

namespace Deskizr.Application.Tickets.Queries.GetProjectMenu;

/// <summary>The project menu of the signed-in user (roadmap item P-009).</summary>
public interface IGetProjectMenuQuery
{
    Task<Either<Error, ProjectMenuDto>> Execute(Contracts.Tickets.GetProjectMenu query, CancellationToken cancellationToken);
}

/// <summary>
/// The original's <c>NavigationController.ProjectMenu</c> (<c>TicketDesk.Web.Client/Controllers/NavigationController.cs:21-42</c>): the
/// projects by name, none when there are fewer than two; the user's selected project, 0 when none is selected or it no longer exists
/// (<c>ProjectExtensions.GetUserSelectedProjectIdAsync</c>, <c>Models/Extensions/ProjectExtensions.cs:10-30</c>, which also writes the 0
/// back; the port reads it as 0 without writing, as the ticket center does).
/// </summary>
public sealed class GetProjectMenuQuery(IReadOnlyDataStore store) : IGetProjectMenuQuery
{
    public async Task<Either<Error, ProjectMenuDto>> Execute(Contracts.Tickets.GetProjectMenu query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var projects = await store.Query<Project>()
            .OrderBy(project => project.ProjectName)
            .Select(project => new ProjectMenuItemDto(project.ProjectId, project.ProjectName))
            .ToListAsync(cancellationToken);
        var selected = await store.Query<UserSetting>()
            .Where(setting => setting.UserId == query.UserId)
            .Select(setting => setting.SelectedProjectId)
            .SingleOrDefaultAsync(cancellationToken) ?? 0;
        if (projects.All(project => project.ProjectId != selected))
        {
            selected = 0;
        }

        return new ProjectMenuDto(selected, projects.Count < 2 ? [] : [.. projects]);
    }
}
