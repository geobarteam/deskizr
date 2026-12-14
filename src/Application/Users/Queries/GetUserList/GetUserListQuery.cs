using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Users.Domain;
using Deskizr.Contracts.Users;
using LanguageExt;
using Microsoft.EntityFrameworkCore;

namespace Deskizr.Application.Users.Queries.GetUserList;

/// <summary>One page of the user list (roadmap item P-020).</summary>
public interface IGetUserListQuery
{
    Task<Either<Error, UserListDto>> Execute(Contracts.Users.GetUserList query, CancellationToken cancellationToken);
}

/// <summary>
/// The original's <c>GetUsersForListAsync</c> (<c>TicketDesk.Web.Client/Controllers/UserAdministrationController.cs:224-238</c>) and its
/// <c>_UserList.cshtml</c>: the users by display name, 25 a page; each with the display names of their roles, in the order of the role
/// table's key, and whether a lock holds. A page before the first is invalid, as PagedList refuses it.
/// </summary>
public sealed class GetUserListQuery(IReadOnlyDataStore store, IClock clock) : IGetUserListQuery
{
    public const int PageSize = 25;

    public async Task<Either<Error, UserListDto>> Execute(Contracts.Users.GetUserList query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (query.Page < 1)
        {
            return Error.Invalid("The page must be 1 or more.");
        }

        var count = await store.Query<TicketDeskUser>().CountAsync(cancellationToken);
        var users = await store.Query<TicketDeskUser>()
            .OrderBy(user => user.DisplayName)
            .Skip((query.Page - 1) * PageSize)
            .Take(PageSize)
            .Select(user => new { user.Id, user.UserName, user.DisplayName, user.LockoutEndDateUtc, RoleIds = user.Roles.Select(role => role.RoleId).ToList() })
            .ToListAsync(cancellationToken);
        var roles = await store.Query<TicketDeskRole>().OrderBy(role => role.Id).ToListAsync(cancellationToken);
        var now = clock.Now.UtcDateTime;
        return new UserListDto(
            [.. users.Select(user => new UserListItemDto(
                user.Id,
                user.UserName,
                user.DisplayName,
                [.. roles.Where(role => user.RoleIds.Contains(role.Id)).Select(role => role.DisplayName!)],
                UserAccountRules.IsLockedOnList(user.LockoutEndDateUtc, now)))],
            query.Page,
            (count + PageSize - 1) / PageSize);
    }
}
