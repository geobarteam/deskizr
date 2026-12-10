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

/// <summary>What the seed of users needs from the data store.</summary>
public interface IUserRepository
{
    Task<IReadOnlyList<TicketDeskRole>> RolesAsync(CancellationToken cancellationToken);

    Task<TicketDeskUser?> FindByIdAsync(string id, CancellationToken cancellationToken);

    Task<bool> UserNameExistsAsync(string userName, CancellationToken cancellationToken);

    void Add(TicketDeskRole role);

    void Add(TicketDeskUser user);
}

/// <summary>The gateway to password hashing (the hash format ASP.NET Core Identity verifies).</summary>
public interface IPasswordHashGateway
{
    string Hash(string password);
}
