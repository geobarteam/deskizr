namespace Deskizr.Application.Users.Domain;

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

    /// <summary>Whether a user name is one of the demo accounts, which user administration leaves alone in demo mode (DEV-46).</summary>
    public static bool IsDemoAccount(string? userName) =>
        string.Equals(userName, AdminUserName, StringComparison.OrdinalIgnoreCase)
        || Recreated.Any(demoUser => string.Equals(userName, demoUser.UserName, StringComparison.OrdinalIgnoreCase));
}
