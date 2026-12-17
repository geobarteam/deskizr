namespace Deskizr.Application.Users.Domain;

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
