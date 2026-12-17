using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Deskizr.Application.Shared.Infrastructure;
using Deskizr.Application.Users.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.Extensions.Caching.Memory;

namespace Deskizr.Application.Users.Infrastructure;

/// <summary><c>dbo.IdentityUsers</c> as the migration script makes it.</summary>
public sealed class TicketDeskUserMapping : IEntityTypeConfiguration<TicketDeskUser>
{
    public void Configure(EntityTypeBuilder<TicketDeskUser> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("IdentityUsers", "dbo");
        builder.HasKey(user => user.Id);
        builder.Property(user => user.LockoutEndDateUtc).HasColumnType("datetime");
        builder.HasMany(user => user.Roles).WithOne().HasForeignKey(userRole => userRole.UserId);
    }
}

/// <summary><c>dbo.IdentityRoles</c>.</summary>
public sealed class TicketDeskRoleMapping : IEntityTypeConfiguration<TicketDeskRole>
{
    public void Configure(EntityTypeBuilder<TicketDeskRole> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("IdentityRoles", "dbo");
        builder.HasKey(role => role.Id);
    }
}

/// <summary><c>dbo.IdentityUserRoles</c>.</summary>
public sealed class TicketDeskUserRoleMapping : IEntityTypeConfiguration<TicketDeskUserRole>
{
    public void Configure(EntityTypeBuilder<TicketDeskUserRole> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("IdentityUserRoles", "dbo");
        builder.HasKey(userRole => new { userRole.UserId, userRole.RoleId });
        builder.HasOne<TicketDeskRole>().WithMany().HasForeignKey(userRole => userRole.RoleId);
    }
}

/// <summary><c>notifications.SubscriberPushNotificationSettings</c> as the migration script makes it.</summary>
public sealed class SubscriberNotificationSettingMapping : IEntityTypeConfiguration<SubscriberNotificationSetting>
{
    public void Configure(EntityTypeBuilder<SubscriberNotificationSetting> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("SubscriberPushNotificationSettings", "notifications");
        builder.HasKey(settings => settings.SubscriberId);
        builder.HasMany(settings => settings.Destinations).WithOne().HasForeignKey(destination => destination.SubscriberId);
    }
}

/// <summary><c>notifications.PushNotificationDestinations</c>.</summary>
public sealed class NotificationDestinationMapping : IEntityTypeConfiguration<NotificationDestination>
{
    public void Configure(EntityTypeBuilder<NotificationDestination> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("PushNotificationDestinations", "notifications");
        builder.HasKey(destination => destination.DestinationId);
    }
}

/// <summary>Users and roles on the data store.</summary>
public sealed class UserRepository(DataStore store) : IUserRepository
{
    public async Task<IReadOnlyList<TicketDeskRole>> RolesAsync(CancellationToken cancellationToken) =>
        await store.Set<TicketDeskRole>().ToListAsync(cancellationToken);

    public Task<TicketDeskUser?> FindByIdAsync(string id, CancellationToken cancellationToken) =>
        store.Set<TicketDeskUser>().Include(user => user.Roles).SingleOrDefaultAsync(user => user.Id == id, cancellationToken);

    public Task<TicketDeskUser?> FindByNameAsync(string userName, CancellationToken cancellationToken) =>
        store.Set<TicketDeskUser>().SingleOrDefaultAsync(user => user.UserName == userName, cancellationToken);

    public Task<TicketDeskUser?> FindByEmailAsync(string email, CancellationToken cancellationToken) =>
        store.Set<TicketDeskUser>().SingleOrDefaultAsync(user => user.Email == email, cancellationToken);

    public async Task<IReadOnlyList<TicketDeskUser>> UsersInRoleAsync(string roleName, CancellationToken cancellationToken)
    {
        var roleIds = store.Set<TicketDeskRole>().Where(role => role.Name == roleName).Select(role => role.Id);
        return await store.Set<TicketDeskUser>().Where(user => user.Roles.Any(userRole => roleIds.Contains(userRole.RoleId))).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<string>> RoleNamesAsync(string userId, CancellationToken cancellationToken) =>
        await store.Set<TicketDeskUserRole>()
            .Where(userRole => userRole.UserId == userId)
            .Join(store.Set<TicketDeskRole>(), userRole => userRole.RoleId, role => role.Id, (_, role) => role.Name)
            .ToListAsync(cancellationToken);

    public Task<bool> UserNameExistsAsync(string userName, CancellationToken cancellationToken) =>
        store.Set<TicketDeskUser>().AnyAsync(user => user.UserName == userName, cancellationToken);

    public Task<SubscriberNotificationSetting?> NotificationSettingsAsync(string userId, CancellationToken cancellationToken) =>
        store.Set<SubscriberNotificationSetting>().Include(settings => settings.Destinations)
            .SingleOrDefaultAsync(settings => settings.SubscriberId == userId, cancellationToken);

    public async Task<string?> SecuritySettingsJsonAsync(CancellationToken cancellationToken) =>
        await store.Database
            .SqlQuery<string?>($"SELECT SecuritySettingsJson AS [Value] FROM dbo.ApplicationSettings WHERE ApplicationName = N'TicketDesk'")
            .SingleOrDefaultAsync(cancellationToken);

    public Task<bool> EmailDestinationExistsAsync(string address, CancellationToken cancellationToken) =>
        store.Set<NotificationDestination>().AnyAsync(
            destination => destination.DestinationAddress == address && destination.DestinationType == SubscriberNotificationSetting.EmailDestination, cancellationToken);

    public async Task RemoveOtherUsersAndRolesAsync(string userId, CancellationToken cancellationToken) =>
        await store.Database.ExecuteSqlInterpolatedAsync(
            $"""
            DELETE FROM dbo.IdentityUsers WHERE Id <> {userId};
            DELETE FROM dbo.IdentityRoles WHERE Name NOT IN (N'TdAdministrators', N'TdHelpDeskUsers', N'TdInternalUsers', N'TdPendingUsers');
            DELETE userRole FROM dbo.IdentityUserRoles userRole JOIN dbo.IdentityRoles role ON role.Id = userRole.RoleId
                WHERE userRole.UserId = {userId} AND role.Name <> N'TdAdministrators';
            """,
            cancellationToken);

    public void Add(TicketDeskRole role) => store.Add(role);

    public void Add(TicketDeskUser user) => store.Add(user);

    public void Add(SubscriberNotificationSetting settings) => store.Add(settings);

    public void Remove(TicketDeskUser user) => store.Remove(user);
}

/// <summary>Every entry of the API's memory cache removed, as the original's restart empties its <c>MemoryCache.Default</c>.</summary>
public sealed class MemoryCacheGateway(IMemoryCache cache) : IMemoryCacheGateway
{
    public void Clear() => ((MemoryCache)cache).Clear();
}

/// <summary>
/// Password hashes in ASP.NET Core Identity's current format; its hasher also verifies ASP.NET Identity 2's version 2 hashes, which
/// it answers as needing a new hash (DEV-6).
/// </summary>
public sealed class PasswordHashGateway : IPasswordHashGateway
{
    private static readonly PasswordHasher<object> Hasher = new();

    public string Hash(string password) => Hasher.HashPassword(new object(), password);

    public PasswordCheck Verify(string? hash, string password) =>
        hash is null
            ? PasswordCheck.Failed
            : Hasher.VerifyHashedPassword(new object(), hash, password) switch
            {
                PasswordVerificationResult.Success => PasswordCheck.Success,
                PasswordVerificationResult.SuccessRehashNeeded => PasswordCheck.SuccessRehashNeeded,
                _ => PasswordCheck.Failed,
            };
}

/// <summary><c>deskizr.UserSessions</c> (DEV-6), the port's own table beside the original's schema.</summary>
public sealed class UserSessionMapping : IEntityTypeConfiguration<UserSession>
{
    public void Configure(EntityTypeBuilder<UserSession> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("UserSessions", "deskizr");
        builder.HasKey(session => session.Id);
        builder.Property(session => session.Id).ValueGeneratedNever();
    }
}

/// <summary>Sessions on the data store.</summary>
public sealed class SessionRepository(DataStore store) : ISessionRepository
{
    public Task<UserSession?> FindByTokenHashAsync(string tokenHash, CancellationToken cancellationToken) =>
        store.Set<UserSession>().SingleOrDefaultAsync(session => session.TokenHash == tokenHash, cancellationToken);

    public void Add(UserSession session) => store.Add(session);
}

/// <summary>A token is 32 bytes of the cryptographic generator, in base64url; it is stored as the hex of its SHA-256 hash.</summary>
public sealed class SessionTokenGateway : ISessionTokenGateway
{
    public string NewToken() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));

    public string HashOf(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
