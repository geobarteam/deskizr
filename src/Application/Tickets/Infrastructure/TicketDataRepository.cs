using Deskizr.Application.Shared.Infrastructure;
using Deskizr.Application.Tickets.Domain;
using Microsoft.EntityFrameworkCore;

namespace Deskizr.Application.Tickets.Infrastructure;

/// <summary>The domain data on the data store.</summary>
public sealed class TicketDataRepository(DataStore store) : ITicketDataRepository
{
    public async Task<bool> IsNewAsync(CancellationToken cancellationToken) => !await store.Set<Project>().AnyAsync(cancellationToken);

    public async Task RemoveAllDataAsync(CancellationToken cancellationToken)
    {
        // In the order the original removes them (DemoDataManager.cs:26-33); the notifications before the subscribers they reference.
        await store.Database.ExecuteSqlRawAsync(
            """
            DELETE FROM dbo.UserSettings;
            DELETE FROM dbo.TicketTags;
            DELETE FROM dbo.TicketEventNotifications;
            DELETE FROM dbo.TicketSubscribers;
            DELETE FROM dbo.TicketEvents;
            DELETE FROM dbo.Tickets;
            DELETE FROM dbo.Projects WHERE ProjectName <> N'Default';
            DELETE FROM dbo.ApplicationSettings WHERE ApplicationName = N'TicketDesk';
            """,
            cancellationToken);
    }

    public async Task RemoveAllPushNotificationDataAsync(CancellationToken cancellationToken)
    {
        // The queue's items go with their destinations (the schema's cascade), the ticket items before them.
        await store.Database.ExecuteSqlRawAsync(
            """
            DELETE FROM notifications.TicketPushNotificationItems;
            DELETE FROM notifications.PushNotificationDestinations;
            DELETE FROM notifications.SubscriberPushNotificationSettings;
            DELETE FROM notifications.ApplicationPushNotificationSettings;
            """,
            cancellationToken);
    }

    public Task<Project> FirstProjectAsync(CancellationToken cancellationToken) =>
        store.Set<Project>().OrderBy(project => project.ProjectId).FirstAsync(cancellationToken);

    public void Add(Project project) => store.Add(project);

    public void Add(Ticket ticket) => store.Add(ticket);

    public void Add(ApplicationSetting settings) => store.Add(settings);
}
