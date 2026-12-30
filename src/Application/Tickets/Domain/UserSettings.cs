namespace Deskizr.Application.Tickets.Domain;

/// <summary>A user's settings to change.</summary>
public static class UserSettings
{
    /// <summary>The user's settings, or new ones added for a user who has none yet (<c>UserSettingsManager.cs:44-53</c>).</summary>
    public static async Task<UserSetting> LoadAsync(IUserSettingRepository repository, string userId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(repository);
        var setting = await repository.FindAsync(userId, cancellationToken);
        if (setting is null)
        {
            setting = new UserSetting { UserId = userId };
            repository.Add(setting);
        }

        return setting;
    }
}
