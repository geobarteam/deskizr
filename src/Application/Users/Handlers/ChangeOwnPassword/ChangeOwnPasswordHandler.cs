using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Users.Domain;
using Deskizr.Contracts.Users;
using LanguageExt;
using ControllerStrings = Deskizr.Contracts.Localization.Controllers.Strings;

namespace Deskizr.Application.Users.Handlers.ChangeOwnPassword;

/// <summary>The signed-in user changes their password (roadmap item P-005).</summary>
public interface IChangeOwnPasswordHandler
{
    /// <summary>The session of the request, kept for the browser session; invalid in demo mode and for a wrong current password.</summary>
    Task<Either<Error, SessionDto>> Handle(Contracts.Users.ChangeOwnPassword command, CancellationToken cancellationToken);
}

/// <summary>
/// The original's <c>AccountController.ChangePassword</c> POST (<c>TicketDesk.Web.Client/Controllers/AccountController.cs:53-81</c>): in
/// demo mode refused for every user; otherwise ASP.NET Identity 2's <c>ChangePasswordAsync</c> (the current password checked, then the
/// new hash and a new security stamp) and a sign-in again for the browser session, which here keeps the request's session.
/// </summary>
public sealed class ChangeOwnPasswordHandler(
    IUserRepository users,
    ISessionRepository sessions,
    IPasswordHashGateway passwords,
    ISessionTokenGateway tokens,
    IUnitOfWork unitOfWork) : IChangeOwnPasswordHandler
{
    /// <summary>ASP.NET Identity 2's message for a wrong current password (its resource <c>PasswordMismatch</c>).</summary>
    public const string IncorrectPassword = "Incorrect password.";

    public async Task<Either<Error, SessionDto>> Handle(Contracts.Users.ChangeOwnPassword command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (command.DemoMode)
        {
            return Error.Invalid(ControllerStrings.UnableToChangeDemoUser);
        }

        var user = await users.FindByIdAsync(command.UserId, cancellationToken);
        var session = await sessions.FindByTokenHashAsync(tokens.HashOf(command.SessionToken), cancellationToken);
        if (user is null || session is null)
        {
            return Error.NotFound("No signed-in user.");
        }

        if (passwords.Verify(user.PasswordHash, command.OldPassword) == PasswordCheck.Failed)
        {
            return Error.Invalid(IncorrectPassword);
        }

        user.ChangePassword(passwords.Hash(command.NewPassword));
        session.SignInAgain(user);
        await unitOfWork.SaveAsync(cancellationToken);
        return new SessionDto(command.SessionToken, session.Expires, session.Persistent);
    }
}
