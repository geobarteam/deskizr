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

/// <summary>A TicketDesk role (<c>dbo.IdentityRoles</c>, <c>TicketDesk.Web.Identity/Model/TicketDeskRole.cs</c>).</summary>
public sealed class TicketDeskRole
{
    /// <summary>The discriminator ASP.NET Identity 2's table per hierarchy wrote for a TicketDesk role.</summary>
    public const string RoleDiscriminator = "TicketDeskRole";

    public string Id { get; set; } = Guid.NewGuid().ToString();

    public required string Name { get; set; }

    public string? DisplayName { get; set; }

    public string? Description { get; set; }

    public string Discriminator { get; set; } = RoleDiscriminator;
}

/// <summary>A user in a role (<c>dbo.IdentityUserRoles</c>).</summary>
public sealed class TicketDeskUserRole
{
    public required string UserId { get; set; }

    public required string RoleId { get; set; }
}

/// <summary>A demo user of the original (<c>DemoIdentityDataManager.cs:62-80</c>): who, and in which role.</summary>
public sealed record DemoUser(string Id, string UserName, string DisplayName, string Role)
{
    /// <summary>The demo users' password in the original's code (<c>DemoIdentityDataManager.cs:92</c>).</summary>
    public const string Password = "123456";

    public const string AdminUserName = "admin@example.com";

    /// <summary>The demo users always set up again, in the original's order.</summary>
    public static IReadOnlyList<DemoUser> Recreated { get; } =
    [
        new("72bdddfb-805a-4883-94b9-aa494f5f52dc", "staff@example.com", "HelpDesk User", "TdHelpDeskUsers"),
        new("17f78f38-fa68-445f-90de-38896140db28", "user@example.com", "Regular User", "TdInternalUsers"),
    ];

    /// <summary>The demo administrator, set up only while no user has its user name.</summary>
    public static DemoUser Admin { get; } = new("64165817-9cb5-472f-8bfb-6a35ca54be6a", AdminUserName, "Admin User", "TdAdministrators");
}

/// <summary>
/// A signed-in session (DEV-6, <c>deskizr.UserSessions</c>): the API's cookie and the session token beside it both carry the token,
/// stored here only as its hash. It slides as the original's application cookie does (14 days from its last use), holds the user's
/// security stamp of its sign-in, and ends at sign-out.
/// </summary>
public sealed class UserSession
{
    /// <summary>How long a session lives after its last use: the OWIN cookie's default <c>ExpireTimeSpan</c>, sliding.</summary>
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(14);

    /// <summary>How often the last use is written: a request within a minute of the last one does not slide the session again.</summary>
    public static readonly TimeSpan SlideEvery = TimeSpan.FromMinutes(1);

    public Guid Id { get; set; }

    public required string UserId { get; set; }

    public required string TokenHash { get; set; }

    public string? SecurityStamp { get; set; }

    public bool Persistent { get; set; }

    public DateTimeOffset Created { get; set; }

    public DateTimeOffset LastUsed { get; set; }

    public DateTimeOffset Expires { get; set; }

    public DateTimeOffset? Revoked { get; set; }

    public static UserSession Start(TicketDeskUser user, string tokenHash, bool persistent, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(user);
        return new UserSession
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TokenHash = tokenHash,
            SecurityStamp = user.SecurityStamp,
            Persistent = persistent,
            Created = now,
            LastUsed = now,
            Expires = now + Lifetime,
        };
    }

    /// <summary>
    /// Valid while not signed out, not expired, and the user's security stamp is the one of the sign-in (the original validates the
    /// stamp every 30 minutes, <c>Startup.Auth.cs:44-46</c>; here on every request).
    /// </summary>
    public bool IsValidFor(TicketDeskUser user, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(user);
        return Revoked is null && Expires > now && user.Id == UserId && user.SecurityStamp == SecurityStamp;
    }

    /// <summary>Slides the session forward; true when it moved (at most once a minute).</summary>
    public bool Slide(DateTimeOffset now)
    {
        if (now - LastUsed < SlideEvery)
        {
            return false;
        }

        LastUsed = now;
        Expires = now + Lifetime;
        return true;
    }

    public void Revoke(DateTimeOffset now) => Revoked ??= now;

    /// <summary>
    /// The user signed in again after a password change (<c>AccountController.cs:73</c>, <c>SignInAsync(user, isPersistent: false)</c>):
    /// the session goes on under the user's new security stamp, for the browser session only. The user's other sessions, still on the old
    /// stamp, end.
    /// </summary>
    public void SignInAgain(TicketDeskUser user)
    {
        ArgumentNullException.ThrowIfNull(user);
        SecurityStamp = user.SecurityStamp;
        Persistent = false;
    }
}

/// <summary>
/// A user's push notification settings (<c>notifications.SubscriberPushNotificationSettings</c>, <c>TicketDesk.PushNotifications</c>):
/// here only for the e-mail destination a saved profile changes. The notification settings themselves are a later roadmap item's.
/// </summary>
public sealed class SubscriberNotificationSetting
{
    public const string EmailDestination = "email";

    public required string SubscriberId { get; set; }

    public bool IsEnabled { get; set; }

    public List<NotificationDestination> Destinations { get; } = [];

    /// <summary>
    /// The original's <c>ResetMailEmailDestination</c> (<c>AccountController.cs:128-142</c>): the e-mail destination of the old address,
    /// or a new one, takes the new address and the new display name.
    /// </summary>
    public void ResetEmailDestination(string? oldEmail, string email, string displayName)
    {
        var destination = Destinations.FirstOrDefault(d => d.DestinationType == EmailDestination && d.DestinationAddress == oldEmail);
        if (destination is null)
        {
            destination = new NotificationDestination { SubscriberId = SubscriberId, DestinationType = EmailDestination };
            Destinations.Add(destination);
        }

        destination.DestinationAddress = email;
        destination.SubscriberName = displayName;
    }

    /// <summary>The subscriber id of the new ticket broadcast's settings (<c>Startup.PushNotifications.cs:101</c>).</summary>
    public const string NewTicketBroadcast = "new ticket broadcast";

    /// <summary>
    /// The original's <c>EnsureBroadcastNotificaitonsConfiguration</c> (<c>Startup.PushNotifications.cs:98-175</c>) on the broadcast's
    /// settings: with a custom address, a destination for it added when it is not there yet (DEV-39); otherwise the e-mail destinations made to match <paramref name="staff"/>
    /// by address and display name, those of nobody there taken out of the list and one added for each one missing; then on or off as the
    /// broadcast is.
    /// </summary>
    public void SetBroadcastDestinations(bool isBroadcastEnabled, bool toCustomAddress, string? address, string? displayName, IReadOnlyCollection<(string? Email, string? DisplayName)> staff)
    {
        ArgumentNullException.ThrowIfNull(staff);
        if (toCustomAddress && !string.IsNullOrEmpty(address))
        {
            // DEV-39: the original adds the custom address again at every start and fails there on the unique index; the port adds it once.
            if (!Destinations.Any(destination => destination.DestinationType == EmailDestination && destination.DestinationAddress == address))
            {
                Destinations.Add(new NotificationDestination { SubscriberId = NewTicketBroadcast, DestinationAddress = address, DestinationType = EmailDestination, SubscriberName = displayName });
            }
        }
        else
        {
            var existing = Destinations.Where(destination => destination.DestinationType == EmailDestination && destination.SubscriberId == NewTicketBroadcast).ToArray();
            foreach (var gone in existing.Where(destination => !staff.Any(user => user.Email == destination.DestinationAddress && user.DisplayName == destination.SubscriberName)))
            {
                Destinations.Remove(gone);
            }

            foreach (var user in staff.Where(user => !existing.Any(destination => user.Email == destination.DestinationAddress && user.DisplayName == destination.SubscriberName)))
            {
                Destinations.Add(new NotificationDestination { SubscriberId = NewTicketBroadcast, DestinationAddress = user.Email, DestinationType = EmailDestination, SubscriberName = user.DisplayName });
            }
        }

        IsEnabled = isBroadcastEnabled;
    }
}

/// <summary>A place a user's notifications go (<c>notifications.PushNotificationDestinations</c>).</summary>
public sealed class NotificationDestination
{
    public int DestinationId { get; set; }

    public string? SubscriberName { get; set; }

    public string? DestinationAddress { get; set; }

    public string? DestinationType { get; set; }

    public string? SubscriberId { get; set; }
}

/// <summary>
/// The roles a registered user gets (roadmap item P-006): the default new user roles of TicketDesk's security settings
/// (<c>dbo.ApplicationSettings.SecuritySettingsJson</c>), and always TdPendingUsers, which the original adds whenever the list is set
/// (<c>TicketDesk.Domain/Model/ApplicaitonSettingsModel/ApplicationSecuritySetting.cs:41-52</c>); without settings, the original's default.
/// </summary>
public static class NewUserRoles
{
    public const string PendingUsers = "TdPendingUsers";

    public static IReadOnlyList<string> From(string? securitySettingsJson)
    {
        var roles = new List<string>();
        if (!string.IsNullOrEmpty(securitySettingsJson))
        {
            using var settings = System.Text.Json.JsonDocument.Parse(securitySettingsJson);
            // A list that is no array fails, as the original's setter fails on a null list (ApplicationSecuritySetting.cs:46).
            if (settings.RootElement.TryGetProperty("DefaultNewUserRoles", out var list))
            {
                roles.AddRange(list.EnumerateArray().Select(role => role.GetString()!));
            }
        }

        if (!roles.Contains(PendingUsers))
        {
            roles.Add(PendingUsers);
        }

        return roles;
    }
}

/// <summary>What the sign-in and the seed of users need from the data store.</summary>
public interface IUserRepository
{
    Task<IReadOnlyList<TicketDeskRole>> RolesAsync(CancellationToken cancellationToken);

    Task<TicketDeskUser?> FindByIdAsync(string id, CancellationToken cancellationToken);

    /// <summary>The user of this user name, whatever the case (the database's collation, as ASP.NET Identity 2's <c>FindByNameAsync</c>).</summary>
    Task<TicketDeskUser?> FindByNameAsync(string userName, CancellationToken cancellationToken);

    /// <summary>The user of this e-mail address, whatever the case (ASP.NET Identity 2's <c>FindByEmailAsync</c>).</summary>
    Task<TicketDeskUser?> FindByEmailAsync(string email, CancellationToken cancellationToken);

    /// <summary>The members of one role.</summary>
    Task<IReadOnlyList<TicketDeskUser>> UsersInRoleAsync(string roleName, CancellationToken cancellationToken);

    /// <summary>The names of the roles of a user.</summary>
    Task<IReadOnlyList<string>> RoleNamesAsync(string userId, CancellationToken cancellationToken);

    Task<bool> UserNameExistsAsync(string userName, CancellationToken cancellationToken);

    /// <summary>A user's notification settings with their destinations, or null when the user has none.</summary>
    Task<SubscriberNotificationSetting?> NotificationSettingsAsync(string userId, CancellationToken cancellationToken);

    /// <summary>TicketDesk's security settings as stored (the JSON of <c>dbo.ApplicationSettings</c>), or null when there are none.</summary>
    Task<string?> SecuritySettingsJsonAsync(CancellationToken cancellationToken);

    /// <summary>True when an e-mail destination has this address, whoever's it is.</summary>
    Task<bool> EmailDestinationExistsAsync(string address, CancellationToken cancellationToken);

    /// <summary>
    /// Removes every user but <paramref name="userId"/> (with their roles, logins, claims and sessions, the schema's cascades), every role
    /// but the four stock roles, and that user's other roles than TdAdministrators, at once: what the original's
    /// <c>DemoIdentityDataManager.RemoveIdentity</c> leaves (<c>DemoIdentityDataManager.cs:25-50</c>), which removes every role and makes the
    /// stock roles again, with the same names.
    /// </summary>
    Task RemoveOtherUsersAndRolesAsync(string userId, CancellationToken cancellationToken);

    void Add(TicketDeskRole role);

    void Add(TicketDeskUser user);

    void Add(SubscriberNotificationSetting settings);

    /// <summary>A user taken away with their roles (the original's <c>UserManager.Delete</c>).</summary>
    void Remove(TicketDeskUser user);
}

/// <summary>The sessions on the data store.</summary>
public interface ISessionRepository
{
    Task<UserSession?> FindByTokenHashAsync(string tokenHash, CancellationToken cancellationToken);

    void Add(UserSession session);
}

/// <summary>What checking a password says (ASP.NET Core Identity's <c>PasswordVerificationResult</c>).</summary>
public enum PasswordCheck
{
    Failed,
    Success,

    /// <summary>Right, in an older format (ASP.NET Identity 2's version 2 hash): hashed again in the current one (DEV-6).</summary>
    SuccessRehashNeeded,
}

/// <summary>The gateway to password hashing (the hash format ASP.NET Core Identity verifies, the version 2 format included).</summary>
/// <summary>
/// The gateway to what the API keeps in memory (roadmap item P-025, DEV-21): the user display names (<c>GetUserDisplayInfoQuery</c>), the
/// only cache the original's restart forgot.
/// </summary>
public interface IMemoryCacheGateway
{
    void Clear();
}

public interface IPasswordHashGateway
{
    string Hash(string password);

    PasswordCheck Verify(string? hash, string password);
}

/// <summary>The gateway to session tokens: a new random token, and the hash under which a token is stored.</summary>
public interface ISessionTokenGateway
{
    string NewToken();

    string HashOf(string token);
}
