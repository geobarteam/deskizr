using Deskizr.Application.Shared.Infrastructure;
using Deskizr.Application.Tickets.Domain;
using Markdig;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Deskizr.Application.Tickets.Infrastructure;

/// <summary><c>dbo.Projects</c> as the migration script makes it.</summary>
public sealed class ProjectMapping : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("Projects", "dbo");
        builder.HasKey(project => project.ProjectId);
        builder.Property<byte[]>("Version").IsRowVersion();
    }
}

/// <summary><c>dbo.Tickets</c>: the created date is the database's default, the status its number.</summary>
public sealed class TicketMapping : IEntityTypeConfiguration<Ticket>
{
    public void Configure(EntityTypeBuilder<Ticket> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("Tickets", "dbo");
        builder.HasKey(ticket => ticket.TicketId);
        builder.Property(ticket => ticket.CreatedDate).HasDefaultValueSql("sysdatetimeoffset()").ValueGeneratedOnAdd();
        builder.Property(ticket => ticket.EstimatedDuration).HasPrecision(18, 2);
        builder.Property(ticket => ticket.ActualDuration).HasPrecision(18, 2);
        builder.Property<byte[]>("Version").IsRowVersion();
        builder.HasOne(ticket => ticket.Project).WithMany().HasForeignKey(ticket => ticket.ProjectId);
        builder.HasMany(ticket => ticket.TicketEvents).WithOne().HasForeignKey(ticketEvent => ticketEvent.TicketId);
        builder.HasMany(ticket => ticket.TicketTags).WithOne().HasForeignKey(tag => tag.TicketId);
        builder.HasMany(ticket => ticket.TicketSubscribers).WithOne().HasForeignKey(subscriber => subscriber.TicketId);
    }
}

/// <summary><c>dbo.TicketSubscribers</c>, keyed by the ticket and the user.</summary>
public sealed class TicketSubscriberMapping : IEntityTypeConfiguration<TicketSubscriber>
{
    public void Configure(EntityTypeBuilder<TicketSubscriber> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("TicketSubscribers", "dbo");
        builder.HasKey(subscriber => new { subscriber.TicketId, subscriber.SubscriberId });
    }
}

/// <summary>The tickets' subscribers on the data store.</summary>
public sealed class TicketSubscriberRepository(DataStore store) : ITicketSubscriberRepository
{
    public Task<bool> TicketExistsAsync(int ticketId, CancellationToken cancellationToken) =>
        store.Set<Ticket>().AnyAsync(ticket => ticket.TicketId == ticketId, cancellationToken);

    /// <summary>The subscription with its notifications tracked, so that removing it removes them (P-014).</summary>
    public async Task<TicketSubscriber?> FindAsync(int ticketId, string subscriberId, CancellationToken cancellationToken)
    {
        await store.Set<TicketEventNotification>()
            .Where(notification => notification.TicketId == ticketId && notification.SubscriberId == subscriberId)
            .LoadAsync(cancellationToken);
        return await store.Set<TicketSubscriber>()
            .SingleOrDefaultAsync(subscriber => subscriber.TicketId == ticketId && subscriber.SubscriberId == subscriberId, cancellationToken);
    }

    public void Add(TicketSubscriber subscriber) => store.Add(subscriber);

    public void Remove(TicketSubscriber subscriber) => store.Remove(subscriber);
}

/// <summary>
/// Markdown rendered with Markdig, configured to the original's MarkdownSharp options (<c>StringExtensions.HtmlFromMarkdown</c>:
/// automatic links, e-mail links and a line break for each new line; DEV-11), and every HTML sanitized with HtmlSanitizer's defaults, as
/// the original's <c>new HtmlSanitizer().Sanitize</c>.
/// </summary>
public sealed class TicketTextGateway : ITicketTextGateway
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .UseAutoLinks()
        .UseSoftlineBreakAsHardlineBreak()
        .Build();

    private readonly Ganss.Xss.HtmlSanitizer sanitizer = new();

    public string ToSafeHtml(string? text, bool isHtml)
    {
        var content = text ?? string.Empty;
        return sanitizer.Sanitize(isHtml ? content : Markdown.ToHtml(content, Pipeline));
    }
}

/// <summary>
/// The file store on the file system, as the original's without Azure settings (<c>TicketDeskFileStore</c>,
/// <c>TicketDeskFileStorage.cs:39, 47-142</c>): a ticket's files in <c>ticketdesk-attachments/&lt;ticket id&gt;</c> under the store's folder,
/// listed by name; a form's pending files in <c>ticketdesk-attachments/pending</c>, each named <c>&lt;name&gt;.&lt;temporary id&gt;</c>, so an
/// existing store of the original is read as it stands.
/// </summary>
public sealed class AttachmentStoreGateway(FileStoreSetting setting) : IAttachmentStoreGateway
{
    public IReadOnlyList<string> ListAttachments(int ticketId) => [.. ListAttachmentSizes(ticketId).Select(file => file.Name)];

    public IReadOnlyList<(string Name, long Size)> ListAttachmentSizes(int ticketId)
    {
        var folder = TicketFolder(ticketId);
        return Directory.Exists(folder)
            ? [.. new DirectoryInfo(folder).EnumerateFiles().OrderBy(file => file.Name, StringComparer.OrdinalIgnoreCase).Select(file => (file.Name, file.Length))]
            : [];
    }

    public Stream? OpenAttachment(int ticketId, string fileName)
    {
        var path = Path.Combine(TicketFolder(ticketId), fileName);
        return File.Exists(path) ? File.OpenRead(path) : null;
    }

    public async Task SavePendingAsync(Guid tempId, string fileName, byte[] content, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(PendingFolder);
        await File.WriteAllBytesAsync(PendingPath(tempId, fileName), content, cancellationToken);
    }

    public void DeletePending(Guid tempId, string fileName) => File.Delete(PendingPath(tempId, fileName));

    public void DeleteAttachment(int ticketId, string fileName) => File.Delete(Path.Combine(TicketFolder(ticketId), fileName));

    public IReadOnlyList<string> CommitPending(Guid tempId, int ticketId)
    {
        var suffix = "." + tempId.ToString();
        var pending = Directory.Exists(PendingFolder)
            ? Directory.EnumerateFiles(PendingFolder, "*" + suffix).Select(file => Path.GetFileName(file)[..^suffix.Length]).Order(StringComparer.OrdinalIgnoreCase).ToList()
            : [];
        var folder = TicketFolder(ticketId);
        foreach (var name in pending)
        {
            Directory.CreateDirectory(folder);
            var target = TicketAttachments.FreeName(name, candidate => File.Exists(Path.Combine(folder, candidate)));
            File.Move(PendingPath(tempId, name), Path.Combine(folder, target));
        }

        return pending;
    }

    private string Root => Path.Combine(setting.Path, "ticketdesk-attachments");

    private string PendingFolder => Path.Combine(Root, "pending");

    private string TicketFolder(int ticketId) => Path.Combine(Root, ticketId.ToString(System.Globalization.CultureInfo.InvariantCulture));

    private string PendingPath(Guid tempId, string fileName) => Path.Combine(PendingFolder, $"{fileName}.{tempId}");
}

/// <summary><c>dbo.TicketEvents</c>, keyed by the ticket and its own identity.</summary>
public sealed class TicketEventMapping : IEntityTypeConfiguration<TicketEvent>
{
    public void Configure(EntityTypeBuilder<TicketEvent> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("TicketEvents", "dbo");
        builder.HasKey(ticketEvent => new { ticketEvent.TicketId, ticketEvent.EventId });
        builder.Property(ticketEvent => ticketEvent.EventId).UseIdentityColumn();
        builder.Property<byte[]>("Version").IsRowVersion();
        builder.HasMany(ticketEvent => ticketEvent.TicketEventNotifications).WithOne()
            .HasForeignKey(notification => new { notification.TicketId, notification.EventId });
    }
}

/// <summary>
/// <c>dbo.TicketEventNotifications</c>, keyed by the event and the subscriber; a subscriber's notifications go with the subscriber, as the
/// original's save deletes them when it removes the subscriber (roadmap item P-014).
/// </summary>
public sealed class TicketEventNotificationMapping : IEntityTypeConfiguration<TicketEventNotification>
{
    public void Configure(EntityTypeBuilder<TicketEventNotification> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("TicketEventNotifications", "dbo");
        builder.HasKey(notification => new { notification.TicketId, notification.EventId, notification.SubscriberId });
        builder.Property<byte[]>("Version").IsRowVersion();
        builder.HasOne<TicketSubscriber>().WithMany().HasForeignKey(notification => new { notification.TicketId, notification.SubscriberId })
            .OnDelete(DeleteBehavior.ClientCascade);
    }
}

/// <summary><c>dbo.TicketTags</c>.</summary>
public sealed class TicketTagMapping : IEntityTypeConfiguration<TicketTag>
{
    public void Configure(EntityTypeBuilder<TicketTag> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("TicketTags", "dbo");
        builder.HasKey(tag => tag.TicketTagId);
    }
}

/// <summary><c>dbo.ApplicationSettings</c>, one row per application name.</summary>
public sealed class ApplicationSettingMapping : IEntityTypeConfiguration<ApplicationSetting>
{
    public void Configure(EntityTypeBuilder<ApplicationSetting> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("ApplicationSettings", "dbo");
        builder.HasKey(settings => settings.ApplicationName);
    }
}

/// <summary><c>dbo.UserSettings</c>, one row per user.</summary>
public sealed class UserSettingMapping : IEntityTypeConfiguration<UserSetting>
{
    public void Configure(EntityTypeBuilder<UserSetting> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("UserSettings", "dbo");
        builder.HasKey(setting => setting.UserId);
    }
}

/// <summary>The users' settings on the data store.</summary>
public sealed class UserSettingRepository(DataStore store) : IUserSettingRepository
{
    public Task<UserSetting?> FindAsync(string userId, CancellationToken cancellationToken) =>
        store.Set<UserSetting>().SingleOrDefaultAsync(setting => setting.UserId == userId, cancellationToken);

    public void Add(UserSetting setting) => store.Add(setting);
}

/// <summary>The projects on the data store.</summary>
public sealed class ProjectRepository(DataStore store) : IProjectRepository
{
    public Task<bool> ExistsAsync(int projectId, CancellationToken cancellationToken) =>
        store.Set<Project>().AnyAsync(project => project.ProjectId == projectId, cancellationToken);

    public Task<Project?> FindAsync(int projectId, CancellationToken cancellationToken) =>
        store.Set<Project>().SingleOrDefaultAsync(project => project.ProjectId == projectId, cancellationToken);

    public Task<int> CountAsync(CancellationToken cancellationToken) => store.Set<Project>().CountAsync(cancellationToken);

    public async Task<IReadOnlyList<Ticket>> TicketsOfAsync(int projectId, CancellationToken cancellationToken) =>
        await store.Set<Ticket>().Where(ticket => ticket.ProjectId == projectId).ToListAsync(cancellationToken);

    public void Add(Project project) => store.Add(project);

    public void Remove(Project project) => store.Remove(project);
}

/// <summary>The tickets added (roadmap item P-011) and changed (P-012) on the data store.</summary>
public sealed class TicketRepository(DataStore store) : ITicketRepository
{
    public void Add(Ticket ticket) => store.Add(ticket);

    public Task<Ticket?> FindAsync(int ticketId, CancellationToken cancellationToken) =>
        store.Set<Ticket>()
            .Include(ticket => ticket.TicketSubscribers)
            .Include(ticket => ticket.TicketTags)
            .Include(ticket => ticket.Project)
            .AsSplitQuery()
            .SingleOrDefaultAsync(ticket => ticket.TicketId == ticketId, cancellationToken);

    public Task<string?> ProjectNameAsync(int projectId, CancellationToken cancellationToken) =>
        store.Set<Project>().Where(project => project.ProjectId == projectId).Select(project => project.ProjectName).SingleOrDefaultAsync(cancellationToken);

    public async Task<ApplicationSetting> SettingsAsync(CancellationToken cancellationToken) =>
        await store.Set<ApplicationSetting>().AsNoTracking().SingleOrDefaultAsync(setting => setting.ApplicationName == ApplicationSetting.TicketDesk, cancellationToken)
            ?? ApplicationSetting.Default();
}

/// <summary>The application settings on the data store (roadmap item P-019).</summary>
public sealed class ApplicationSettingRepository(DataStore store) : IApplicationSettingRepository
{
    public Task<ApplicationSetting?> FindAsync(CancellationToken cancellationToken) =>
        store.Set<ApplicationSetting>().SingleOrDefaultAsync(setting => setting.ApplicationName == ApplicationSetting.TicketDesk, cancellationToken);

    public void Add(ApplicationSetting settings) => store.Add(settings);
}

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
