namespace Deskizr.Application.Tickets.Domain;

/// <summary>The users' settings on the data store.</summary>
public interface IUserSettingRepository
{
    Task<UserSetting?> FindAsync(string userId, CancellationToken cancellationToken);

    void Add(UserSetting setting);
}
