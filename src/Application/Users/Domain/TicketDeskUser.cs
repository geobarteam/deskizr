namespace Deskizr.Application.Users.Domain;

/// <summary>A TicketDesk user (<c>dbo.IdentityUsers</c>, <c>TicketDesk.Web.Identity/Model/TicketDeskUser.cs</c> on ASP.NET Identity 2).</summary>
public sealed class TicketDeskUser
{
    public required string Id { get; set; }

    public required string UserName { get; set; }

    public string? Email { get; set; }

    public required string DisplayName { get; set; }

    public bool EmailConfirmed { get; set; }

    public string? PasswordHash { get; set; }

    public string? SecurityStamp { get; set; }

    public string? PhoneNumber { get; set; }

    public bool PhoneNumberConfirmed { get; set; }

    public bool TwoFactorEnabled { get; set; }

    public DateTime? LockoutEndDateUtc { get; set; }

    public bool LockoutEnabled { get; set; }

    public int AccessFailedCount { get; set; }

    public List<TicketDeskUserRole> Roles { get; } = [];

    /// <summary>Failures before a lockout (<c>TicketDeskUserManager.cs:71</c>).</summary>
    public const int MaxFailedAccessAttempts = 5;

    /// <summary>How long a lockout lasts (<c>TicketDeskUserManager.cs:70</c>).</summary>
    public static readonly TimeSpan LockoutTime = TimeSpan.FromMinutes(5);

    /// <summary>ASP.NET Identity 2's <c>IsLockedOutAsync</c>: lockout on, and its end not passed yet.</summary>
    public bool IsLockedOut(DateTime nowUtc) => LockoutEnabled && LockoutEndDateUtc >= nowUtc;

    /// <summary>
    /// ASP.NET Identity 2's <c>AccessFailedAsync</c>: one more failure; at the fifth, the lockout starts and the count starts again.
    /// </summary>
    public void AccessFailed(DateTime nowUtc)
    {
        AccessFailedCount++;
        if (AccessFailedCount >= MaxFailedAccessAttempts)
        {
            LockoutEndDateUtc = nowUtc + LockoutTime;
            AccessFailedCount = 0;
        }
    }

    /// <summary>
    /// The original's <c>SetLockout</c> check (<c>UserAdministrationController.cs:286-289</c>): the form's lock or disabled account differs
    /// from the lock that holds, a lock without end counting as disabled.
    /// </summary>
    public bool LockoutChanges(bool locked, bool disabled, DateTime nowUtc)
    {
        var currentlyLocked = IsLockedOut(nowUtc);
        var currentlyDisabled = currentlyLocked && LockoutEndDateUtc == DateTime.MaxValue;
        return currentlyDisabled != disabled || currentlyLocked != locked;
    }

    /// <summary>A password that was right: the failures are forgotten (<c>ResetAccessFailedCountAsync</c>).</summary>
    public void AccessSucceeded() => AccessFailedCount = 0;

    /// <summary>ASP.NET Identity 2's <c>ChangePasswordAsync</c> once the current password was right: the new hash and a new security stamp.</summary>
    public void ChangePassword(string passwordHash)
    {
        PasswordHash = passwordHash;
        SecurityStamp = Guid.NewGuid().ToString();
    }

    /// <summary>
    /// In demo mode the profile of a demo user cannot change: one whose e-mail address ends in <c>@example.com</c>, whatever the case
    /// (<c>AccountController.cs:102-106</c>).
    /// </summary>
    public bool IsDemoUser => Email is not null && Email.EndsWith("@example.com", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// The state the original's user manager gives a user it creates with a password (ASP.NET Identity 2's <c>UserManager.Create</c>
    /// with TicketDesk's lockout on by default): a new security stamp, nothing confirmed, no failed access, no lockout end.
    /// </summary>
    public void Create(string passwordHash)
    {
        EmailConfirmed = false;
        PasswordHash = passwordHash;
        SecurityStamp = Guid.NewGuid().ToString();
        PhoneNumber = null;
        PhoneNumberConfirmed = false;
        TwoFactorEnabled = false;
        LockoutEndDateUtc = null;
        LockoutEnabled = true;
        AccessFailedCount = 0;
    }
}
