using Deskizr.Application.Shared.Domain;
using Deskizr.Contracts.Tickets;
using LanguageExt;

namespace Deskizr.Application.Users.Queries.GetUsersInRole;

/// <summary>The users of one role, as a filter offers them (roadmap item P-008).</summary>
public interface IGetUsersInRoleQuery
{
    Task<Either<Error, UserOptionDto[]>> Execute(Contracts.Users.GetUsersInRole query, CancellationToken cancellationToken);
}
