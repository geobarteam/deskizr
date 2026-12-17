using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Users.Domain;
using Deskizr.Contracts.Tickets;
using Deskizr.Contracts.Users;
using LanguageExt;
using Microsoft.EntityFrameworkCore;

namespace Deskizr.Application.Users.Queries.GetUserEdit;

/// <summary>A user's edit page (roadmap item P-020).</summary>
public interface IGetUserEditQuery
{
    Task<Either<Error, UserEditDto>> Execute(Contracts.Users.GetUserEdit query, CancellationToken cancellationToken);
}

/// <summary>
/// The original's <c>UserAdministrationController.Edit</c> (<c>TicketDesk.Web.Client/Controllers/UserAdministrationController.cs:88-102</c>)
/// and its <c>UserAccountInfoViewModel</c>: no account for a user who does not exist; otherwise the account with its lock and disabled
/// account as the original's view model reads them (the stored end taken as the server's local time), its roles by name, and every role
/// by name and display name in the order of the role table's key.
/// </summary>
public sealed class GetUserEditQuery(IReadOnlyDataStore store, IClock clock) : IGetUserEditQuery
{
    public async Task<Either<Error, UserEditDto>> Execute(Contracts.Users.GetUserEdit query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var roles = await store.Query<TicketDeskRole>().OrderBy(role => role.Id).ToListAsync(cancellationToken);
        var options = roles.Select(role => new RoleOptionDto(role.Name, role.DisplayName)).ToArray();
        var user = await store.Query<TicketDeskUser>().Include(user => user.Roles).SingleOrDefaultAsync(user => user.Id == query.Id, cancellationToken);
        if (user is null)
        {
            return new UserEditDto(null, null, options);
        }

        var (locked, disabled) = UserAccountRules.OnEditPage(user.LockoutEndDateUtc, clock.Now.UtcDateTime, TimeZoneInfo.Local);
        var account = new UserAccountForm
        {
            Id = user.Id,
            UserName = user.UserName,
            Email = user.Email,
            DisplayName = user.DisplayName,
            IsLocked = locked,
            IsDisabled = disabled,
            Roles = [.. roles.Where(role => user.Roles.Any(userRole => userRole.RoleId == role.Id)).Select(role => role.Name)],
        };
        return new UserEditDto(account, user.LockoutEndDateUtc, options);
    }
}
