using Deskizr.Application.Shared.Domain;
using Deskizr.Contracts.Tickets;
using LanguageExt;

namespace Deskizr.Application.Tickets.Queries.GetProjects;

/// <summary>Every project with its number of tickets (roadmap item P-018).</summary>
public interface IGetProjectsQuery
{
    Task<Either<Error, ProjectListItemDto[]>> Execute(Contracts.Tickets.GetProjects query, CancellationToken cancellationToken);
}
