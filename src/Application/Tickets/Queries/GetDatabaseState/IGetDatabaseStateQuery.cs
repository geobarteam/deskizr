using Deskizr.Application.Shared.Domain;
using Deskizr.Contracts.Tickets;
using LanguageExt;

namespace Deskizr.Application.Tickets.Queries.GetDatabaseState;

/// <summary>The database's state for the first-run setup (roadmap item P-024).</summary>
public interface IGetDatabaseStateQuery
{
    Task<Either<Error, DatabaseStateDto>> Execute(Contracts.Tickets.GetDatabaseState query, CancellationToken cancellationToken);
}
