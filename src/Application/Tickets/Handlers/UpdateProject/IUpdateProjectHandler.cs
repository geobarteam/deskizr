using Deskizr.Application.Shared.Domain;
using Deskizr.Contracts.Tickets;
using LanguageExt;

namespace Deskizr.Application.Tickets.Handlers.UpdateProject;

/// <summary>A project's name and description changed (roadmap item P-018).</summary>
public interface IUpdateProjectHandler
{
    /// <summary>Saved true when something changed; not found for a project that does not exist.</summary>
    Task<Either<Error, ProjectSavedDto>> Handle(Contracts.Tickets.UpdateProject command, CancellationToken cancellationToken);
}
