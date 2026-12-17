using Deskizr.Application.Shared.Domain;
using LanguageExt;

namespace Deskizr.Application.Users.Handlers.SetUpAdministrator;

/// <summary>The first-run setup's administrator (roadmap item P-024), after create-database made the schema and seeded the roles.</summary>
public interface ISetUpAdministratorHandler
{
    Task<Either<Error, Unit>> Handle(Contracts.Users.SetUpAdministrator command, CancellationToken cancellationToken);
}
