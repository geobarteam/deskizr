using Deskizr.Application.Shared.Domain;
using Deskizr.Contracts.Tickets;
using LanguageExt;

namespace Deskizr.Application.Tickets.Handlers.CreateDatabase;

/// <summary>The first-run setup's create-database (roadmap item P-024): the database and its schema.</summary>
public interface ICreateDatabaseHandler
{
    /// <summary>The demo settings for the seed that follows; not found with the setup off; a conflict once the database is ready (DEV-20).</summary>
    Task<Either<Error, CreatedDatabaseDto>> Handle(Contracts.Tickets.CreateDatabase command, CancellationToken cancellationToken);
}
