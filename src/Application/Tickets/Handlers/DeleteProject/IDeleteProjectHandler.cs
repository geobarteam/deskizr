using Deskizr.Application.Shared.Domain;
using Deskizr.Contracts.Tickets;
using LanguageExt;

namespace Deskizr.Application.Tickets.Handlers.DeleteProject;

/// <summary>A project removed, its tickets moved to another (roadmap item P-018).</summary>
public interface IDeleteProjectHandler
{
    Task<Either<Error, ProjectDeletedDto>> Handle(Contracts.Tickets.DeleteProject command, CancellationToken cancellationToken);
}
