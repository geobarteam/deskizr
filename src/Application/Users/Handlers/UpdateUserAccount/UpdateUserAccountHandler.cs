using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Users.Domain;
using LanguageExt;
using ControllerStrings = Deskizr.Contracts.Localization.Controllers.Strings;

namespace Deskizr.Application.Users.Handlers.UpdateUserAccount;

/// <summary>An administrator saves a user's account (roadmap item P-020).</summary>
public interface IUpdateUserAccountHandler
{
    /// <summary>Done; not found for a user who does not exist; invalid with each message of the refusal, one per line.</summary>
    Task<Either<Error, Unit>> Handle(Contracts.Users.UpdateUserAccount command, CancellationToken cancellationToken);
}

/// <summary>
/// The original's <c>UserAdministrationController.Edit</c> POST (<c>TicketDesk.Web.Client/Controllers/UserAdministrationController.cs:104-172</c>),
/// once its form passed: in demo mode an account whose new e-mail address ends in <c>@example.com</c> is refused; otherwise the lock
/// first, then the user name, e-mail address and display name under ASP.NET Identity 2's user validator, then the roles. The original
/// commits each step on its own, so a lock it changed stays changed when the account is refused after it; here the lock is saved alone
/// then, and everything together otherwise.
/// </summary>
public sealed class UpdateUserAccountHandler(IUserRepository users, IClock clock, IUnitOfWork unitOfWork) : IUpdateUserAccountHandler
{
    /// <summary>ASP.NET Identity 2's refusal of a lock on an account without lockout.</summary>
    public const string LockoutNotEnabled = "Lockout is not enabled for this user.";

    /// <summary>The refusal of a save of a user who does not exist (the original fails with an error page there).</summary>
    public const string NoSuchUser = "No such user.";

    public async Task<Either<Error, Unit>> Handle(Contracts.Users.UpdateUserAccount command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var account = command.Account;
        // The controller sets the account's id from its route.
        var user = await users.FindByIdAsync(account.Id!, cancellationToken);
        if (user is null)
        {
            return Error.NotFound(NoSuchUser);
        }

        if (command.DemoMode && account.Email is { } address && address.EndsWith("@example.com", StringComparison.OrdinalIgnoreCase))
        {
            return Error.Invalid(ControllerStrings.UnableToChangeDemoUser);
        }

        var now = clock.Now.UtcDateTime;
        if (user.LockoutChanges(account.IsLocked, account.IsDisabled, now))
        {
            if (!user.LockoutEnabled)
            {
                return Error.Invalid(LockoutNotEnabled);
            }

            user.LockoutEndDateUtc = UserAccountRules.LockoutEnd(account.IsLocked, account.IsDisabled, now);
        }

        // An empty user name or address is refused by the validator whatever these find.
        var nameOwner = await users.FindByNameAsync(account.UserName!, cancellationToken);
        var emailOwner = await users.FindByEmailAsync(account.Email!, cancellationToken);
        var errors = UserAccountRules.Validate(
            account.UserName, account.Email, nameOwner is not null && nameOwner.Id != user.Id, emailOwner is not null && emailOwner.Id != user.Id);
        if (errors.Count > 0)
        {
            await unitOfWork.SaveAsync(cancellationToken);
            return Error.Invalid(string.Join('\n', errors));
        }

        user.UserName = account.UserName!;
        user.Email = account.Email;
        user.DisplayName = account.DisplayName!;

        var roles = await users.RolesAsync(cancellationToken);
        var current = user.Roles.Select(userRole => roles.Single(role => role.Id == userRole.RoleId).Name).ToList();
        var changes = UserAccountRules.RoleChanges(current, account.Roles, command.CurrentUserId == user.Id, [.. roles.Select(role => role.Name)]);
        user.Roles.RemoveAll(userRole => changes.Remove.Contains(roles.Single(role => role.Id == userRole.RoleId).Name));
        foreach (var name in changes.Add)
        {
            user.Roles.Add(new TicketDeskUserRole { UserId = user.Id, RoleId = roles.Single(role => role.Name == name).Id });
        }

        await unitOfWork.SaveAsync(cancellationToken);
        return Unit.Default;
    }
}
