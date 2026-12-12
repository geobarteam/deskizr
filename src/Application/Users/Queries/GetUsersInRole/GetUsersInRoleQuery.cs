using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Users.Domain;
using Deskizr.Contracts.Tickets;
using LanguageExt;
using Microsoft.EntityFrameworkCore;

namespace Deskizr.Application.Users.Queries.GetUsersInRole;

/// <summary>The users of one role, as a filter offers them (roadmap item P-008).</summary>
public interface IGetUsersInRoleQuery
{
    Task<Either<Error, UserOptionDto[]>> Execute(Contracts.Users.GetUsersInRole query, CancellationToken cancellationToken);
}

/// <summary>
/// The original's <c>FilterBarViewModel.GetUsersInRole</c> (<c>TicketDesk.Web.Client/Models/FilterBarViewModel.cs:194-206</c>): the
/// members of the role itself, by their display names.
/// </summary>
public sealed class GetUsersInRoleQuery(IReadOnlyDataStore store) : IGetUsersInRoleQuery
{
    public async Task<Either<Error, UserOptionDto[]>> Execute(Contracts.Users.GetUsersInRole query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var roleIds = store.Query<TicketDeskRole>().Where(role => role.Name == query.RoleName).Select(role => role.Id);
        return await store.Query<TicketDeskUser>()
            .Where(user => user.Roles.Any(userRole => roleIds.Contains(userRole.RoleId)))
            .OrderBy(user => user.DisplayName)
            .Select(user => new UserOptionDto(user.Id, user.DisplayName))
            .ToArrayAsync(cancellationToken);
    }
}
