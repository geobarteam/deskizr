using Deskizr.Application.Shared.Infrastructure;
using Deskizr.Application.Users.Domain;
using Microsoft.EntityFrameworkCore;

namespace Deskizr.Application.Users.Infrastructure;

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
