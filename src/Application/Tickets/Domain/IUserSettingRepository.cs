namespace Deskizr.Application.Tickets.Domain;

/// <summary>The users' settings on the data store.</summary>
public interface IUserSettingRepository
{
    Task<UserSetting?> FindAsync(string userId, CancellationToken cancellationToken);

    /// <summary>The settings of the users who have the project selected, to change (roadmap item P-018).</summary>
    Task<IReadOnlyList<UserSetting>> WithProjectSelectedAsync(int projectId, CancellationToken cancellationToken);

    void Add(UserSetting setting);
}
