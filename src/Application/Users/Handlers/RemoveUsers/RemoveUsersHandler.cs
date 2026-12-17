using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Users.Domain;
using LanguageExt;

namespace Deskizr.Application.Users.Handlers.RemoveUsers;

/// <summary>"Remove Demo Data" for the users (roadmap item P-025).</summary>
public interface IRemoveUsersHandler
{
    Task<Either<Error, Unit>> Handle(Contracts.Users.RemoveUsers command, CancellationToken cancellationToken);
}

/// <summary>
/// The original's <c>DemoIdentityDataManager.RemoveIdentity</c> (<c>DemoIdentityDataManager.cs:25-50</c>): every user but the signed-in
/// administrator removed, the roles back to the four stock roles, and that administrator in TdAdministrators alone. The original removes
/// every role, makes the stock roles again and puts the administrator back in TdAdministrators; the port keeps the stock roles and the
/// administrator's membership of TdAdministrators, which leaves the same names and memberships (a role's id is seen nowhere). The
/// administrator's session stays; the sessions of the users removed end with them.
/// </summary>
public sealed class RemoveUsersHandler(IUserRepository users) : IRemoveUsersHandler
{
    public async Task<Either<Error, Unit>> Handle(Contracts.Users.RemoveUsers command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        await users.RemoveOtherUsersAndRolesAsync(command.CurrentUserId, cancellationToken);
        return Unit.Default;
    }
}
