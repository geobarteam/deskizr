using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Users.Domain;
using LanguageExt;

namespace Deskizr.Application.Users.Handlers.SetUpAdministrator;

/// <summary>The first-run setup's administrator (roadmap item P-024), after create-database made the schema and seeded the roles.</summary>
public interface ISetUpAdministratorHandler
{
    Task<Either<Error, Unit>> Handle(Contracts.Users.SetUpAdministrator command, CancellationToken cancellationToken);
}

/// <summary>
/// The rest of the original's <c>FirstRunSetupController.CreateDatabase</c> (<c>FirstRunSetupController.cs:187-237</c>). A user name nobody
/// has: a new user named and addressed by the e-mail address, with the display name and the password, in TdAdministrators, and their e-mail
/// notification settings on that address and name. A user name that exists (a demo user, when demo mode seeded them with the schema): that
/// user's password reset (a new security stamp, as Identity 2's <c>ResetPasswordAsync</c> gives), the display name set, and TdAdministrators
/// added when missing; their notification settings are left as they are. The controller reaches it only while the database was not ready
/// (DEV-20).
/// </summary>
public sealed class SetUpAdministratorHandler(IUserRepository users, IPasswordHashGateway passwords, IUnitOfWork unitOfWork) : ISetUpAdministratorHandler
{
    public const string AdministratorsRole = "TdAdministrators";

    public async Task<Either<Error, Unit>> Handle(Contracts.Users.SetUpAdministrator command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var administrators = (await users.RolesAsync(cancellationToken)).Single(role => role.Name == AdministratorsRole);
        var named = await users.FindByNameAsync(command.Email, cancellationToken);
        var user = named is null ? null : await users.FindByIdAsync(named.Id, cancellationToken);
        if (user is null)
        {
            user = new TicketDeskUser { Id = Guid.NewGuid().ToString(), UserName = command.Email, Email = command.Email, DisplayName = command.DisplayName };
            user.Create(passwords.Hash(command.Password));
            user.Roles.Add(new TicketDeskUserRole { UserId = user.Id, RoleId = administrators.Id });
            users.Add(user);
            var settings = new SubscriberNotificationSetting { SubscriberId = user.Id, IsEnabled = true };
            settings.ResetEmailDestination(oldEmail: null, command.Email, command.DisplayName);
            users.Add(settings);
        }
        else
        {
            user.PasswordHash = passwords.Hash(command.Password);
            user.SecurityStamp = Guid.NewGuid().ToString();
            user.DisplayName = command.DisplayName;
            if (!user.Roles.Any(role => role.RoleId == administrators.Id))
            {
                user.Roles.Add(new TicketDeskUserRole { UserId = user.Id, RoleId = administrators.Id });
            }
        }

        await unitOfWork.SaveAsync(cancellationToken);
        return Unit.Default;
    }
}
