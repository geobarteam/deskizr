using Deskizr.Application.Shared.Domain;
using Deskizr.Contracts.Tickets;
using LanguageExt;

namespace Deskizr.Application.Tickets.Queries.GetProjectMenu;

/// <summary>The project menu of the signed-in user (roadmap item P-009).</summary>
public interface IGetProjectMenuQuery
{
    Task<Either<Error, ProjectMenuDto>> Execute(Contracts.Tickets.GetProjectMenu query, CancellationToken cancellationToken);
}
