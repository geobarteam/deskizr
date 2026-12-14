using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Domain;
using Deskizr.Contracts.Tickets;
using LanguageExt;

namespace Deskizr.Application.Tickets.Handlers.UpdateProject;

/// <summary>A project's name and description changed (roadmap item P-018).</summary>
public interface IUpdateProjectHandler
{
    /// <summary>Saved true when something changed; not found for a project that does not exist.</summary>
    Task<Either<Error, ProjectSavedDto>> Handle(Contracts.Tickets.UpdateProject command, CancellationToken cancellationToken);
}

/// <summary>
/// The original's <c>ProjectSettingsController.Edit</c> post: the project changed and saved; a save that changes nothing counts no row,
/// and the original then shows the edit page again.
/// </summary>
public sealed class UpdateProjectHandler(IProjectRepository projects, IUnitOfWork unitOfWork) : IUpdateProjectHandler
{
    public async Task<Either<Error, ProjectSavedDto>> Handle(Contracts.Tickets.UpdateProject command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var project = await projects.FindAsync(command.ProjectId, cancellationToken);
        if (project is null)
        {
            return Error.NotFound("The project does not exist.");
        }

        var changed = ProjectSettings.Change(project, command.ProjectName, command.ProjectDescription);
        await unitOfWork.SaveAsync(cancellationToken);
        return new ProjectSavedDto(changed);
    }
}
