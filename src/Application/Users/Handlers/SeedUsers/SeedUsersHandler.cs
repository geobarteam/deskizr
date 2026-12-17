using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Users.Domain;
using Deskizr.Contracts.Localization.Identity;
using LanguageExt;

namespace Deskizr.Application.Users.Handlers.SeedUsers;

/// <summary>Seeds the roles and, in demo mode, the demo users at a start of the API (roadmap item P-003).</summary>
public interface ISeedUsersHandler
{
    Task<Either<Error, Unit>> Handle(Contracts.Users.SeedUsers command, CancellationToken cancellationToken);
}

/// <summary>
/// As the original's identity seed, which runs at every start (<c>TicketDesk.Web.Identity/Migrations/Configuration.cs:40-65</c>): the
/// four roles are created when missing (<c>TicketDeskRoleManager.cs:69-114</c>); in demo mode the staff and regular demo users are set
/// up again, and the administrator too while no user has its user name, each with the demo password and its one role
/// (<c>DemoIdentityDataManager.cs:52-101</c>, which deletes and creates the user again: here the same row is reset).
/// </summary>
public sealed class SeedUsersHandler(IUserRepository users, IPasswordHashGateway passwords, IUnitOfWork unitOfWork) : ISeedUsersHandler
{
    public async Task<Either<Error, Unit>> Handle(Contracts.Users.SeedUsers command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var roles = (await users.RolesAsync(cancellationToken)).ToList();
        foreach (var role in DefaultRoles().Where(role => !roles.Any(existing => existing.Name == role.Name)))
        {
            users.Add(role);
            roles.Add(role);
        }

        if (command.DemoMode)
        {
            var demoUsers = DemoUser.Recreated.ToList();
            // "Create Demo Data" (P-025) passes the signed-in administrator: the original then never adds the demo administrator.
            if (command.CurrentUserId is null && !await users.UserNameExistsAsync(DemoUser.AdminUserName, cancellationToken))
            {
                demoUsers.Add(DemoUser.Admin);
            }

            foreach (var demoUser in demoUsers)
            {
                await SetUpAsync(demoUser, roles.Single(role => role.Name == demoUser.Role), cancellationToken);
            }
        }

        await unitOfWork.SaveAsync(cancellationToken);
        return Unit.Default;
    }

    private static IEnumerable<TicketDeskRole> DefaultRoles() =>
    [
        new() { Name = "TdAdministrators", DisplayName = Strings.Role_Administrator, Description = Strings.Role_Administrator_Description },
        new() { Name = "TdHelpDeskUsers", DisplayName = Strings.Role_HelpDesk, Description = Strings.Role_HelpDesk_Description },
        new() { Name = "TdInternalUsers", DisplayName = Strings.Role_InternalUser, Description = Strings.Role_InternalUser_Description },
        new() { Name = "TdPendingUsers", DisplayName = Strings.Role_PendingApproval, Description = Strings.Role_PendingApproval_Description },
    ];

    private async Task SetUpAsync(DemoUser demoUser, TicketDeskRole role, CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(demoUser.Id, cancellationToken);
        if (user is null)
        {
            user = new TicketDeskUser { Id = demoUser.Id, UserName = demoUser.UserName, DisplayName = demoUser.DisplayName };
            users.Add(user);
        }

        user.UserName = demoUser.UserName;
        user.Email = demoUser.UserName;
        user.DisplayName = demoUser.DisplayName;
        user.Create(passwords.Hash(DemoUser.Password));
        user.Roles.Clear();
        user.Roles.Add(new TicketDeskUserRole { UserId = user.Id, RoleId = role.Id });
    }
}
