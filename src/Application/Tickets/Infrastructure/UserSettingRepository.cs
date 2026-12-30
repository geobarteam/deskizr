using Deskizr.Application.Shared.Infrastructure;
using Deskizr.Application.Tickets.Domain;
using Microsoft.EntityFrameworkCore;

namespace Deskizr.Application.Tickets.Infrastructure;

/// <summary>The users' settings on the data store.</summary>
public sealed class UserSettingRepository(DataStore store) : IUserSettingRepository
{
    public Task<UserSetting?> FindAsync(string userId, CancellationToken cancellationToken) =>
        store.Set<UserSetting>().SingleOrDefaultAsync(setting => setting.UserId == userId, cancellationToken);

    public async Task<IReadOnlyList<UserSetting>> WithProjectSelectedAsync(int projectId, CancellationToken cancellationToken) =>
        await store.Set<UserSetting>().Where(setting => setting.SelectedProjectId == projectId).ToListAsync(cancellationToken);

    public void Add(UserSetting setting) => store.Add(setting);
}
