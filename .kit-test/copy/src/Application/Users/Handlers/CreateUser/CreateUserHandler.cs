using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Users.Domain;
using LanguageExt;

namespace Deskizr.Application.Users.Handlers.CreateUser;

/// <summary>An administrator creates a user (roadmap item P-020).</summary>
public interface ICreateUserHandler
{
    /// <summary>Done; invalid for a user name or an e-mail address another user has (one message per line, the user name's first).</summary>
    Task<Either<Error, Unit>> Handle(Contracts.Users.CreateUser command, CancellationToken cancellationToken);
}

/// <summary>
/// The original's <c>UserAdministrationController.New</c> POST (<c>TicketDesk.Web.Client/Controllers/UserAdministrationController.cs:180-222</c>),
/// once its form passed: ASP.NET Identity 2's <c>CreateAsync(user, password)</c> under TicketDesk's user validator, the default new user
/// roles of the security settings, and e-mail notification settings on the user's address and name (a background work item there, in the
/// same save here). Nobody is signed in.
/// </summary>
public sealed class CreateUserHandler(IUserRepository users, IPasswordHashGateway passwords, IUnitOfWork unitOfWork) : ICreateUserHandler
{
    public async Task<Either<Error, Unit>> Handle(Contracts.Users.CreateUser command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var errors = UserAccountRules.Validate(
            command.UserName,
            command.Email,
            await users.FindByNameAsync(command.UserName, cancellationToken) is not null,
            await users.FindByEmailAsync(command.Email, cancellationToken) is not null);
        if (errors.Count > 0)
        {
            return Error.Invalid(string.Join('\n', errors));
        }

        var user = new TicketDeskUser { Id = Guid.NewGuid().ToString(), UserName = command.UserName, Email = command.Email, DisplayName = command.DisplayName };
        user.Create(passwords.Hash(command.Password));
        var roles = await users.RolesAsync(cancellationToken);
        foreach (var name in NewUserRoles.From(await users.SecuritySettingsJsonAsync(cancellationToken)))
        {
            // ASP.NET Identity 2's AddToRolesAsync fails on a role that does not exist: here Single fails, before anything is saved.
            user.Roles.Add(new TicketDeskUserRole { UserId = user.Id, RoleId = roles.Single(role => role.Name == name).Id });
        }

        users.Add(user);
        var settings = new SubscriberNotificationSetting { SubscriberId = user.Id, IsEnabled = true };
        settings.ResetEmailDestination(oldEmail: null, command.Email, command.DisplayName);
        users.Add(settings);
        await unitOfWork.SaveAsync(cancellationToken);
        return Unit.Default;
    }
}
