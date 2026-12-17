using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Users.Domain;
using Deskizr.Contracts.Users;
using LanguageExt;

namespace Deskizr.Application.Users.Handlers.RegisterUser;

/// <summary>A visitor registers (roadmap item P-006).</summary>
public interface IRegisterUserHandler
{
    /// <summary>
    /// The session of the new user, for the browser session; invalid for a user name or an e-mail address another user has (one message
    /// per line, the user name's first); forbidden while registration is off (DEV-9).
    /// </summary>
    Task<Either<Error, SessionDto>> Handle(Contracts.Users.RegisterUser command, CancellationToken cancellationToken);
}

/// <summary>
/// The original's <c>UserController.Register</c> POST (<c>TicketDesk.Web.Client/Controllers/UserController.cs:68-112</c>) once its form
/// passed: ASP.NET Identity 2's <c>CreateAsync(user, password)</c> under TicketDesk's user validator (<c>TicketDeskUserManager.cs:52-56</c>:
/// a user name and an e-mail address used once, whatever the case), the default new user roles, a sign-in for the browser session, and
/// e-mail notification settings on the user's address and name (a background work item there, in the same save here). The post is refused
/// while registration is off, as the page is (DEV-9; the original's post does not check it).
/// </summary>
public sealed class RegisterUserHandler(
    IUserRepository users,
    ISessionRepository sessions,
    IPasswordHashGateway passwords,
    ISessionTokenGateway tokens,
    IClock clock,
    IUnitOfWork unitOfWork) : IRegisterUserHandler
{
    /// <summary>The refusal while registration is off (DEV-9).</summary>
    public const string RegistrationOff = "Registration is not enabled.";

    public async Task<Either<Error, SessionDto>> Handle(Contracts.Users.RegisterUser command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (!command.RegisterEnabled)
        {
            return Error.Forbidden(RegistrationOff);
        }

        // ASP.NET Identity 2's UserValidator: the user name's message, then the e-mail address's, both when both are taken.
        var taken = new List<string>();
        if (await users.FindByNameAsync(command.UserName, cancellationToken) is not null)
        {
            taken.Add($"Name {command.UserName} is already taken.");
        }

        if (await users.FindByEmailAsync(command.Email, cancellationToken) is not null)
        {
            taken.Add($"Email '{command.Email}' is already taken.");
        }

        if (taken.Count > 0)
        {
            return Error.Invalid(string.Join('\n', taken));
        }

        var user = new TicketDeskUser { Id = Guid.NewGuid().ToString(), UserName = command.UserName, Email = command.Email, DisplayName = command.DisplayName };
        user.Create(passwords.Hash(command.Password));
        var roles = await users.RolesAsync(cancellationToken);
        foreach (var name in NewUserRoles.From(await users.SecuritySettingsJsonAsync(cancellationToken)))
        {
            // ASP.NET Identity 2's AddToRolesAsync fails on a role that does not exist.
            var role = roles.SingleOrDefault(role => role.Name == name) ?? throw new InvalidOperationException($"Role {name} does not exist.");
            user.Roles.Add(new TicketDeskUserRole { UserId = user.Id, RoleId = role.Id });
        }

        users.Add(user);
        var settings = new SubscriberNotificationSetting { SubscriberId = user.Id, IsEnabled = true };
        settings.ResetEmailDestination(oldEmail: null, command.Email, command.DisplayName);
        users.Add(settings);

        var token = tokens.NewToken();
        var session = UserSession.Start(user, tokens.HashOf(token), persistent: false, clock.Now);
        sessions.Add(session);
        await unitOfWork.SaveAsync(cancellationToken);
        return new SessionDto(token, session.Expires, session.Persistent);
    }
}
