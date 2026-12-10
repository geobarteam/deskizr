using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Users.Domain;
using Deskizr.Contracts.Users;
using LanguageExt;
using ControllerStrings = Deskizr.Contracts.Localization.Controllers.Strings;
using LockoutStrings = Deskizr.Contracts.Localization.Views.User.Lockout;

namespace Deskizr.Application.Users.Handlers.SignIn;

/// <summary>Sign-in by user name or e-mail address and password (roadmap item P-004).</summary>
public interface ISignInHandler
{
    /// <summary>The new session; invalid for a wrong user or password, forbidden while the account is locked out.</summary>
    Task<Either<Error, SessionDto>> Handle(Contracts.Users.SignIn command, CancellationToken cancellationToken);
}

/// <summary>
/// The original's <c>UserController.SignIn</c> POST (<c>TicketDesk.Web.Client/Controllers/UserController.cs:128-191</c>) on ASP.NET
/// Identity 2's <c>SignInManager.PasswordSignInAsync</c> with lockout on: the value is tried as a user name, and when that fails and it
/// holds an @, as the e-mail address of a user, whose user name is tried; each try counts a failure. The LDAP fallback is dropped
/// (DEV-8). A right password in the version 2 format is hashed again in the current one (DEV-6).
/// </summary>
public sealed class SignInHandler(
    IUserRepository users,
    ISessionRepository sessions,
    IPasswordHashGateway passwords,
    ISessionTokenGateway tokens,
    IClock clock,
    IUnitOfWork unitOfWork) : ISignInHandler
{
    private enum Outcome
    {
        Failure,
        LockedOut,
        Success,
    }

    public async Task<Either<Error, SessionDto>> Handle(Contracts.Users.SignIn command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var userNameOrEmail = command.UserNameOrEmail ?? string.Empty;
        var password = command.Password ?? string.Empty;

        var user = await users.FindByNameAsync(userNameOrEmail, cancellationToken);
        var outcome = PasswordSignIn(user, password);
        if (outcome != Outcome.Success && userNameOrEmail.Contains('@', StringComparison.Ordinal))
        {
            var byEmail = await users.FindByEmailAsync(userNameOrEmail, cancellationToken);
            if (byEmail is not null)
            {
                user = await users.FindByNameAsync(byEmail.UserName, cancellationToken);
                outcome = PasswordSignIn(user, password);
            }
        }

        if (outcome == Outcome.Success)
        {
            var token = tokens.NewToken();
            var session = UserSession.Start(user!, tokens.HashOf(token), command.RememberMe, clock.Now);
            sessions.Add(session);
            await unitOfWork.SaveAsync(cancellationToken);
            return new SessionDto(token, session.Expires, session.Persistent);
        }

        await unitOfWork.SaveAsync(cancellationToken);
        return outcome == Outcome.LockedOut
            ? Error.Forbidden(LockoutStrings.Lockedout)
            : Error.Invalid(ControllerStrings.InvalidLoginAttempt);
    }

    /// <summary>ASP.NET Identity 2's <c>PasswordSignInAsync(userName, password, isPersistent, shouldLockout: true)</c>.</summary>
    private Outcome PasswordSignIn(TicketDeskUser? user, string password)
    {
        if (user is null)
        {
            return Outcome.Failure;
        }

        var now = clock.Now.UtcDateTime;
        if (user.IsLockedOut(now))
        {
            return Outcome.LockedOut;
        }

        var check = passwords.Verify(user.PasswordHash, password);
        if (check != PasswordCheck.Failed)
        {
            if (check == PasswordCheck.SuccessRehashNeeded)
            {
                user.PasswordHash = passwords.Hash(password);
            }

            user.AccessSucceeded();
            return Outcome.Success;
        }

        user.AccessFailed(now);
        return user.IsLockedOut(now) ? Outcome.LockedOut : Outcome.Failure;
    }
}
