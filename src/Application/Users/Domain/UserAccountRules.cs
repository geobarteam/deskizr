using System.Net.Mail;

namespace Deskizr.Application.Users.Domain;

/// <summary>
/// The rules of a user's account in the user administration (roadmap item P-020): ASP.NET Identity 2's user validator under TicketDesk's
/// settings (<c>TicketDeskUserManager.cs:52-56</c>: any characters in a user name, a unique e-mail address), the lock as the list and the
/// edit page read it, the new end of a lock, and the roles a save changes (<c>UserAdministrationController.cs</c>).
/// </summary>
public static class UserAccountRules
{
    public const string AdministratorsRole = "TdAdministrators";

    /// <summary>
    /// ASP.NET Identity 2's <c>UserValidator.ValidateAsync</c>: the user name's message, then the e-mail address's; an address is checked
    /// for its form before it is checked as taken.
    /// </summary>
    public static IReadOnlyList<string> Validate(string? userName, string? email, bool nameTaken, bool emailTaken)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(userName))
        {
            errors.Add("Name cannot be null or empty.");
        }
        else if (nameTaken)
        {
            errors.Add($"Name {userName} is already taken.");
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            errors.Add("Email cannot be null or empty.");
        }
        else if (!MailAddress.TryCreate(email, out _))
        {
            errors.Add($"Email '{email}' is invalid.");
        }
        else if (emailTaken)
        {
            errors.Add($"Email '{email}' is already taken.");
        }

        return errors;
    }

    /// <summary>The list's lock (<c>UserAdministrationController.cs:232-233</c>): an end still to come, short of the largest date.</summary>
    public static bool IsLockedOnList(DateTime? lockoutEndUtc, DateTime nowUtc)
    {
        var end = lockoutEndUtc ?? DateTime.MinValue;
        return end > nowUtc && end < DateTime.MaxValue;
    }

    /// <summary>
    /// The edit page's lock and disabled account (<c>Models/AccountViewModel.cs:69-76</c>): the stored end, read as the server's local time
    /// and taken to UTC as <c>DateTime.ToUniversalTime</c> does, locked while to come and short of the largest date so taken, disabled at
    /// that date.
    /// </summary>
    public static (bool Locked, bool Disabled) OnEditPage(DateTime? lockoutEndUtc, DateTime nowUtc, TimeZoneInfo local)
    {
        ArgumentNullException.ThrowIfNull(local);
        var end = ToUniversal(lockoutEndUtc ?? DateTime.MinValue, local);
        var largest = ToUniversal(DateTime.MaxValue, local);
        return (end > nowUtc && end < largest, end == largest);
    }

    /// <summary>The new end of a lock (<c>UserAdministrationController.cs:291-299</c>): none, five minutes from now, or the largest date.</summary>
    public static DateTime? LockoutEnd(bool locked, bool disabled, DateTime nowUtc) =>
        disabled ? DateTime.MaxValue : locked ? nowUtc + TicketDeskUser.LockoutTime : null;

    /// <summary>
    /// The roles a save takes away and gives (<c>UserAdministrationController.cs:130-151</c>): Pending Approval is dropped from the choice
    /// when another role is chosen; one's own Administrator role is never taken away; only roles that exist are given.
    /// </summary>
    public static (IReadOnlyList<string> Remove, IReadOnlyList<string> Add) RoleChanges(
        IReadOnlyList<string> current, IReadOnlyList<string> chosen, bool ownAccount, IReadOnlyList<string> knownRoles)
    {
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(chosen);
        var roles = chosen.ToList();
        if (roles.Any(role => role != NewUserRoles.PendingUsers))
        {
            roles.Remove(NewUserRoles.PendingUsers);
        }

        var remove = current.Except(roles);
        if (ownAccount)
        {
            remove = remove.Where(role => !string.Equals(role, AdministratorsRole, StringComparison.OrdinalIgnoreCase));
        }

        return ([.. remove], [.. roles.Except(current).Where(knownRoles.Contains)]);
    }

    private static DateTime ToUniversal(DateTime value, TimeZoneInfo local)
    {
        var ticks = value.Ticks - local.GetUtcOffset(value).Ticks;
        return new DateTime(Math.Clamp(ticks, DateTime.MinValue.Ticks, DateTime.MaxValue.Ticks), DateTimeKind.Unspecified);
    }
}
