using System.Text.Json;

namespace Deskizr.Application.Tickets.Domain;

/// <summary>A ticket's status, stored as its number (the original's <c>TicketDesk.Domain/Model/TicketStatus.cs</c>).</summary>
public enum TicketStatus
{
    Active = 0,
    MoreInfo = 1,
    Resolved = 2,
    Closed = 3,
}

/// <summary>What an event of a ticket records; the values the original stores (<c>TicketDesk.Domain/Model/TicketActivity.cs</c>).</summary>
public enum TicketActivity
{
    EditTicketInfo = 16384,
    Create = 32768,
}

/// <summary>A project tickets belong to (<c>dbo.Projects</c>, <c>TicketDesk.Domain/Model/Project.cs</c>).</summary>
public sealed class Project
{
    /// <summary>The name of the project every database has (<c>TicketDesk.Domain/Migrations/Configuration.cs:34-37</c>).</summary>
    public const string DefaultName = "Default";

    public int ProjectId { get; set; }

    public required string ProjectName { get; set; }

    public string? ProjectDescription { get; set; }

    /// <summary>The project a new database starts with.</summary>
    public static Project Default() => new() { ProjectName = DefaultName, ProjectDescription = "Default project" };
}

/// <summary>A ticket (<c>dbo.Tickets</c>, <c>TicketDesk.Domain/Model/Ticket.cs</c>); its created date is the database's.</summary>
public sealed class Ticket
{
    public int TicketId { get; set; }

    public int ProjectId { get; set; }

    public Project? Project { get; set; }

    public required string TicketType { get; set; }

    public required string Category { get; set; }

    public required string Title { get; set; }

    public required string Details { get; set; }

    public bool IsHtml { get; set; }

    public string? TagList { get; set; }

    public required string CreatedBy { get; set; }

    public DateTimeOffset CreatedDate { get; set; }

    public required string Owner { get; set; }

    public string? AssignedTo { get; set; }

    public TicketStatus TicketStatus { get; set; }

    public DateTimeOffset CurrentStatusDate { get; set; }

    public required string CurrentStatusSetBy { get; set; }

    public required string LastUpdateBy { get; set; }

    public DateTimeOffset LastUpdateDate { get; set; }

    public string? Priority { get; set; }

    public bool AffectsCustomer { get; set; }

    public DateTimeOffset? DueDate { get; set; }

    public decimal? EstimatedDuration { get; set; }

    public decimal? ActualDuration { get; set; }

    public DateTimeOffset? TargetDate { get; set; }

    public DateTimeOffset? ResolutionDate { get; set; }

    public List<TicketEvent> TicketEvents { get; } = [];

    public List<TicketTag> TicketTags { get; } = [];
}

/// <summary>An event of a ticket (<c>dbo.TicketEvents</c>, <c>TicketDesk.Domain/Model/TicketEvent.cs</c>).</summary>
public sealed class TicketEvent
{
    public int TicketId { get; set; }

    public int EventId { get; set; }

    public string? EventDescription { get; set; }

    public string? Comment { get; set; }

    public bool IsHtml { get; set; }

    public required string EventBy { get; set; }

    public DateTimeOffset EventDate { get; set; }

    public TicketActivity ForActivity { get; set; }
}

/// <summary>A tag of a ticket (<c>dbo.TicketTags</c>, <c>TicketDesk.Domain/Model/TicketTag.cs</c>).</summary>
public sealed class TicketTag
{
    public int TicketTagId { get; set; }

    public required string TagName { get; set; }

    public int TicketId { get; set; }
}

/// <summary>
/// TicketDesk's application settings, one row, its parts kept as JSON (<c>dbo.ApplicationSettings</c>,
/// <c>TicketDesk.Domain/Model/ApplicationSettings.cs</c> and <c>ApplicaitonSettingsModel/</c>).
/// </summary>
public sealed class ApplicationSetting
{
    /// <summary>The one application name the original stores its settings under.</summary>
    public const string TicketDesk = "TicketDesk";

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = false };

    public required string ApplicationName { get; set; }

    public string? PermissionsSettingsJson { get; set; }

    public string? SelectListSettingsJson { get; set; }

    public string? SecuritySettingsJson { get; set; }

    public string? ClientSettingsJson { get; set; }

    /// <summary>The settings a new <c>ApplicationSetting</c> of the original holds, serialized as the original serializes them.</summary>
    public static ApplicationSetting Default() => new()
    {
        ApplicationName = TicketDesk,
        PermissionsSettingsJson = JsonSerializer.Serialize(
            new PermissionsSetting(AllowInternalUsersToEditPriority: false, AllowInternalUsersToEditTags: true, AllowInternalUsersToSetAssigned: false, AllowInternalUsersToSetOwner: false),
            Json),
        SelectListSettingsJson = JsonSerializer.Serialize(
            new SelectListSetting(["Software", "Hardware", "Network"], ["High", "Medium", "Low"], ["Problem", "Question", "Request"]), Json),
        SecuritySettingsJson = JsonSerializer.Serialize(new SecuritySetting(["TdPendingUsers"], DefaultLogonDomain: null), Json),
        ClientSettingsJson = JsonSerializer.Serialize(new ClientSetting(new Dictionary<string, string>()), Json),
    };

    private sealed record PermissionsSetting(
        bool AllowInternalUsersToEditPriority, bool AllowInternalUsersToEditTags, bool AllowInternalUsersToSetAssigned, bool AllowInternalUsersToSetOwner);

    private sealed record SelectListSetting(string[] CategoryList, string[] PriorityList, string[] TicketTypesList);

    private sealed record SecuritySetting(string[] DefaultNewUserRoles, string? DefaultLogonDomain);

    private sealed record ClientSetting(Dictionary<string, string> Settings);
}

/// <summary>
/// The demo data the original seeds (<c>TicketDesk.Domain/Migrations/DemoDataManager.cs:38-119</c>): the NullSoft project and 37
/// tickets in the first project, each with its create event and its two tags.
/// </summary>
public static class DemoData
{
    public const string RegularUser = "17f78f38-fa68-445f-90de-38896140db28";
    public const string AdminUser = "64165817-9cb5-472f-8bfb-6a35ca54be6a";
    public const string StaffUser = "72bdddfb-805a-4883-94b9-aa494f5f52dc";

    private const string Details =
        "Lorem ipsum dolor sit amet, consectetur adipiscing elit fusce vel sapien elit in malesuada semper mi, id sollicitudin urna fermentum ut fusce varius nisl ac ipsum gravida vel pretium tellus.";

    private static readonly string[] Titles =
        ["A", "B", "C", "D", "E", "F", "G", "H", "I", "J", "K", "L", "M", "N", "O", "P", "Q", "R", "A1", "B1", "C1", "D1", "E1", "F1", "G1", "H1", "I1", "J1", "K1", "L1", "M1", "N1", "O1", "P1", "Q1", "R1"];

    /// <summary>The project the demo data adds beside the Default project.</summary>
    public static Project Project() => new() { ProjectName = "NullSoft", ProjectDescription = "NullSoft Rocks" };

    /// <summary>
    /// The demo tickets, in the order the original adds them, in <paramref name="project"/>, dated from <paramref name="now"/> (the
    /// server's local time) and each created by an event described as <paramref name="createdDescription"/>.
    /// </summary>
    public static IReadOnlyList<Ticket> Tickets(Project project, DateTimeOffset now, string createdDescription)
    {
        var tickets = new List<Ticket> { NewTicket(project, "Test Unassigned Ticket", "Problem", "Hardware", RegularUser, null, TicketStatus.Active, now, now, now, createdDescription) };
        var n = 0;
        foreach (var title in Titles)
        {
            n--;
            var even = Math.Abs(n) % 2 == 0;
            var date = now.AddDays(n);
            tickets.Add(NewTicket(
                project,
                $"Test Ticket {title}",
                even ? "Question" : "Problem",
                even ? "Hardware" : "Software",
                even ? AdminUser : RegularUser,
                AdminUser,
                title == "L" ? TicketStatus.Closed : TicketStatus.Active,
                date,
                date.AddHours(2),
                now,
                createdDescription));
        }

        return tickets;
    }

    private static Ticket NewTicket(
        Project project, string title, string type, string category, string createdBy, string? assignedTo, TicketStatus status,
        DateTimeOffset statusDate, DateTimeOffset lastUpdate, DateTimeOffset eventDate, string createdDescription)
    {
        var ticket = new Ticket
        {
            Project = project,
            Title = title,
            AffectsCustomer = false,
            AssignedTo = assignedTo,
            Category = category,
            CreatedBy = createdBy,
            TicketStatus = status,
            CurrentStatusDate = statusDate,
            CurrentStatusSetBy = StaffUser,
            Details = Details,
            IsHtml = false,
            LastUpdateBy = StaffUser,
            LastUpdateDate = lastUpdate,
            Owner = createdBy,
            Priority = "Low",
            TagList = "test,moretest",
            TicketType = type,
        };
        ticket.TicketTags.Add(new TicketTag { TagName = "test" });
        ticket.TicketTags.Add(new TicketTag { TagName = "moretest" });
        ticket.TicketEvents.Add(new TicketEvent
        {
            ForActivity = TicketActivity.Create,
            EventBy = createdBy,
            EventDate = eventDate,
            EventDescription = createdDescription,
            IsHtml = false,
        });
        return ticket;
    }
}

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

    /// <summary>The project with the lowest id, the one the original's <c>Projects.First()</c> finds; null when there is none.</summary>
    Task<Project?> FirstProjectAsync(CancellationToken cancellationToken);

    void Add(Project project);

    void Add(Ticket ticket);

    void Add(ApplicationSetting settings);
}
