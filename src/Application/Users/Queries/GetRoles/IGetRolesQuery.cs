using Deskizr.Application.Shared.Domain;
using Deskizr.Contracts.Tickets;
using LanguageExt;

namespace Deskizr.Application.Users.Queries.GetRoles;

/// <summary>Every role, as the default new user roles offer them (roadmap item P-019).</summary>
public interface IGetRolesQuery
{
    Task<Either<Error, RoleOptionDto[]>> Execute(Contracts.Users.GetRoles query, CancellationToken cancellationToken);
}
