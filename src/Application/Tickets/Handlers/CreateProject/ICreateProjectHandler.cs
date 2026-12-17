using Deskizr.Application.Shared.Domain;
using LanguageExt;

namespace Deskizr.Application.Tickets.Handlers.CreateProject;

/// <summary>A new project (roadmap item P-018).</summary>
public interface ICreateProjectHandler
{
    Task<Either<Error, Unit>> Handle(Contracts.Tickets.CreateProject command, CancellationToken cancellationToken);
}
