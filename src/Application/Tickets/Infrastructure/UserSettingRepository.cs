using Deskizr.Application.Shared.Infrastructure;
using Deskizr.Application.Tickets.Domain;
using Microsoft.EntityFrameworkCore;

namespace Deskizr.Application.Tickets.Infrastructure;

/// <summary>The users' settings on the data store.</summary>
public sealed class UserSettingRepository(DataStore store) : IUserSettingRepository
{
    public Task<UserSetting?> FindAsync(string userId, CancellationToken cancellationToken) =>
        store.Set<UserSetting>().SingleOrDefaultAsync(setting => setting.UserId == userId, cancellationToken);

    public void Add(UserSetting setting) => store.Add(setting);
}
