using Deskizr.Application.Shared.Domain;
using LanguageExt;

namespace Deskizr.Application.Tickets.Handlers.ChangeSelectedProject;

/// <summary>The project the user chose in the project menu (roadmap item P-009).</summary>
public interface IChangeSelectedProjectHandler
{
    Task<Either<Error, Unit>> Handle(Contracts.Tickets.ChangeSelectedProject command, CancellationToken cancellationToken);
}
