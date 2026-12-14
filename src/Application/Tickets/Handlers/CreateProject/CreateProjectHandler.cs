using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Domain;
using LanguageExt;

namespace Deskizr.Application.Tickets.Handlers.CreateProject;

/// <summary>A new project (roadmap item P-018).</summary>
public interface ICreateProjectHandler
{
    Task<Either<Error, Unit>> Handle(Contracts.Tickets.CreateProject command, CancellationToken cancellationToken);
}

/// <summary>The original's <c>ProjectSettingsController.New</c> post: the project added with its name and description as bound.</summary>
public sealed class CreateProjectHandler(IProjectRepository projects, IUnitOfWork unitOfWork) : ICreateProjectHandler
{
    public async Task<Either<Error, Unit>> Handle(Contracts.Tickets.CreateProject command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        projects.Add(new Project { ProjectName = command.ProjectName, ProjectDescription = ProjectSettings.Bound(command.ProjectDescription) });
        await unitOfWork.SaveAsync(cancellationToken);
        return Unit.Default;
    }
}
