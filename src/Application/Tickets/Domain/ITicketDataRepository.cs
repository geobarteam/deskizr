namespace Deskizr.Application.Tickets.Domain;

/// <summary>What the seed of the domain data needs from the data store.</summary>
public interface ITicketDataRepository
{
    /// <summary>True when the database holds no project: a new database, on which the original's migrations run its seed.</summary>
    Task<bool> IsNewAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Removes every ticket with its events, tags, subscribers and notifications, every user setting, every project but Default and
    /// the application settings, at once (<c>DemoDataManager.RemoveAllData</c>, which saves on its own).
    /// </summary>
    Task RemoveAllDataAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Removes the notification queue, every notification destination and setting, and the push notification settings, at once
    /// (<c>DemoPushNotificationDataManager.RemoveAllPushNotificationData</c>, which saves on its own).
    /// </summary>
    Task RemoveAllPushNotificationDataAsync(CancellationToken cancellationToken);

    /// <summary>The project with the lowest id, the one the original's <c>Projects.First()</c> finds; it fails as that does when there is none.</summary>
    Task<Project> FirstProjectAsync(CancellationToken cancellationToken);

    void Add(Project project);

    void Add(Ticket ticket);

    void Add(ApplicationSetting settings);
}
