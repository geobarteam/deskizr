using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Domain;
using Deskizr.Contracts.Tickets;
using LanguageExt;

namespace Deskizr.Application.Tickets.Handlers.DeleteProject;

/// <summary>A project removed, its tickets moved to another (roadmap item P-018).</summary>
public interface IDeleteProjectHandler
{
    Task<Either<Error, ProjectDeletedDto>> Handle(Contracts.Tickets.DeleteProject command, CancellationToken cancellationToken);
}

/// <summary>
/// The original's <c>ProjectSettingsController.Delete</c>: a project that does not exist sends back to the list; with one project only, or
/// no project to move the tickets to, nothing changes and the edit page shows again; otherwise the tickets move and the project goes, and
/// the original's redirect to the deleted project's edit page sends to the list.
/// </summary>
public sealed class DeleteProjectHandler(IProjectRepository projects, IUnitOfWork unitOfWork) : IDeleteProjectHandler
{
    public async Task<Either<Error, ProjectDeletedDto>> Handle(Contracts.Tickets.DeleteProject command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var project = await projects.FindAsync(command.ProjectId, cancellationToken);
        if (project is null)
        {
            return new ProjectDeletedDto(true);
        }

        var count = await projects.CountAsync(cancellationToken);
        var reassignTo = await projects.FindAsync(command.ReassignTo, cancellationToken);
        if (!ProjectSettings.MayDelete(count, reassignTo))
        {
            return new ProjectDeletedDto(false);
        }

        foreach (var ticket in await projects.TicketsOfAsync(command.ProjectId, cancellationToken))
        {
            ticket.ProjectId = command.ReassignTo;
        }

        projects.Remove(project);
        await unitOfWork.SaveAsync(cancellationToken);
        return new ProjectDeletedDto(true);
    }
}
