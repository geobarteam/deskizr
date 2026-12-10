using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Users.Domain;
using LanguageExt;
using ControllerStrings = Deskizr.Contracts.Localization.Controllers.Strings;

namespace Deskizr.Application.Users.Handlers.EditOwnProfile;

/// <summary>The signed-in user changes their e-mail address and display name (roadmap item P-005).</summary>
public interface IEditOwnProfileHandler
{
    /// <summary>Done; invalid for a demo user in demo mode and for an e-mail address another user has.</summary>
    Task<Either<Error, Unit>> Handle(Contracts.Users.EditOwnProfile command, CancellationToken cancellationToken);
}

/// <summary>
/// The original's <c>AccountController.EditProfile</c> POST (<c>TicketDesk.Web.Client/Controllers/AccountController.cs:93-126</c>), once
/// its form passed: in demo mode refused for a demo user; otherwise the e-mail address and the display name set (never the user name),
/// under ASP.NET Identity 2's unique e-mail address (<c>TicketDeskUserManager.cs:52-56</c>), and the e-mail notification destination of
/// the old address moved to the new one. The display name the layout shows comes from the user on every request, as the original's
/// sign-in again gave it.
/// </summary>
public sealed class EditOwnProfileHandler(IUserRepository users, IUnitOfWork unitOfWork) : IEditOwnProfileHandler
{
    public async Task<Either<Error, Unit>> Handle(Contracts.Users.EditOwnProfile command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var user = await users.FindByIdAsync(command.UserId, cancellationToken);
        if (user is null)
        {
            return Error.NotFound("No signed-in user.");
        }

        if (command.DemoMode && user.IsDemoUser)
        {
            return Error.Invalid(ControllerStrings.UnableToChangeDemoUser);
        }

        var owner = await users.FindByEmailAsync(command.Email, cancellationToken);
        if (owner is not null && owner.Id != user.Id)
        {
            return Error.Invalid($"Email '{command.Email}' is already taken.");
        }

        var oldEmail = user.Email;
        user.Email = command.Email;
        user.DisplayName = command.DisplayName;

        // The original saves the user first and then reads the settings without a check: a user without them gets the profile saved
        // and an error page (a null reference in ResetMailEmailDestination).
        var settings = await users.NotificationSettingsAsync(user.Id, cancellationToken);
        settings?.ResetEmailDestination(oldEmail, command.Email, command.DisplayName);
        await unitOfWork.SaveAsync(cancellationToken);
        return settings is null
            ? throw new InvalidOperationException("The user has no notification settings.")
            : Unit.Default;
    }
}
