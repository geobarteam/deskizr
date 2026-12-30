using Deskizr.Application.Shared.Domain;
using Deskizr.Contracts.Tickets;
using LanguageExt;

namespace Deskizr.Application.Tickets.Queries.GetProjectEdit;

/// <summary>A project's edit page (roadmap item P-018).</summary>
public interface IGetProjectEditQuery
{
    Task<Either<Error, ProjectEditDto>> Execute(Contracts.Tickets.GetProjectEdit query, CancellationToken cancellationToken);
}
