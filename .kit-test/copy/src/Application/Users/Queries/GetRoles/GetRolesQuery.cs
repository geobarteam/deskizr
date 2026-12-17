using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Users.Domain;
using Deskizr.Contracts.Tickets;
using LanguageExt;
using Microsoft.EntityFrameworkCore;

namespace Deskizr.Application.Users.Queries.GetRoles;

/// <summary>Every role, as the default new user roles offer them (roadmap item P-019).</summary>
public interface IGetRolesQuery
{
    Task<Either<Error, RoleOptionDto[]>> Execute(Contracts.Users.GetRoles query, CancellationToken cancellationToken);
}

/// <summary>
/// The original's <c>ApplicationSettingExtensions.GetDefaultNewUserRolesList</c> (<c>TicketDesk.Web.Client/Models/Extensions/ApplicationSettingExtensions.cs:26-34</c>):
/// every role by its name and display name, in the order of the role table's key, which the original's unordered read of it gives.
/// </summary>
public sealed class GetRolesQuery(IReadOnlyDataStore store) : IGetRolesQuery
{
    public async Task<Either<Error, RoleOptionDto[]>> Execute(Contracts.Users.GetRoles query, CancellationToken cancellationToken) =>
        await store.Query<TicketDeskRole>().OrderBy(role => role.Id).Select(role => new RoleOptionDto(role.Name, role.DisplayName)).ToArrayAsync(cancellationToken);
}
