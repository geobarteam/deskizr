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

/// <summary>
/// What a user does to a ticket, and what an event of it records; the flags the original stores (<c>TicketDesk.Domain/Model/TicketActivity.cs</c>).
/// </summary>
[Flags]
public enum TicketActivity
{
    None = 0,
    AddComment = 1,
    SupplyMoreInfo = 2,
    CancelMoreInfo = 4,
    RequestMoreInfo = 8,
    TakeOver = 16,
    Resolve = 32,
    Assign = 64,
    ReAssign = 128,
    Pass = 256,
    Close = 512,
    ReOpen = 1024,
    GiveUp = 2048,
    ForceClose = 4096,
    ModifyAttachments = 8192,
    EditTicketInfo = 16384,
    Create = 32768,
    CreateOnBehalfOf = 65536,
}

/// <summary>The activities a user may use on a ticket (roadmap item P-010).</summary>
public static class TicketActivities
{
    /// <summary>What an internal user may do (<c>TdDomainSecurityProviderBase.GetInternalUserPermissions</c>).</summary>
    private const TicketActivity InternalUser =
        TicketActivity.ModifyAttachments | TicketActivity.EditTicketInfo | TicketActivity.SupplyMoreInfo | TicketActivity.ReOpen |
        TicketActivity.Create | TicketActivity.AddComment | TicketActivity.Close | TicketActivity.ForceClose;

    /// <summary>What a help desk user may do, and an administrator (<c>GetHelpDeskUserPermissions</c>, <c>GetAdministratorUserPermissions</c>).</summary>
    private const TicketActivity HelpDeskUser =
        InternalUser | TicketActivity.RequestMoreInfo | TicketActivity.CancelMoreInfo | TicketActivity.CreateOnBehalfOf | TicketActivity.TakeOver |
        TicketActivity.Assign | TicketActivity.ReAssign | TicketActivity.Pass | TicketActivity.GiveUp | TicketActivity.Resolve;

    /// <summary>
    /// The original's <c>GetValidTicketActivities</c> (<c>TdDomainSecurityProviderBase.cs:95-114</c>): what the ticket's state allows the user,
    /// and for an administrator also what it allows the owner, kept to what the role permits, in the order of the flags. A user without a
    /// ticket role gets none (the original refuses to read the ticket).
    /// </summary>
    public static IReadOnlyList<TicketActivity> ValidFor(Ticket ticket, string userId, bool isAdministrator, bool isHelpDeskUser, bool isInternalUser)
    {
        ArgumentNullException.ThrowIfNull(ticket);
        var allowed = isAdministrator || isHelpDeskUser ? HelpDeskUser : isInternalUser ? InternalUser : TicketActivity.None;
        var valid = Available(ticket, userId);
        if (isAdministrator)
        {
            valid |= Available(ticket, ticket.Owner);
        }

        valid &= allowed;
        return [.. Enum.GetValues<TicketActivity>().Where(activity => activity != TicketActivity.None && valid.HasFlag(activity))];
    }

    /// <summary>The original's <c>Ticket.GetAvailableActivites</c> (<c>Ticket.cs:311-393</c>) for a saved ticket.</summary>
    private static TicketActivity Available(Ticket ticket, string userId)
    {
        var isOwnedByMe = ticket.Owner == userId;
        var isMoreInfo = ticket.TicketStatus == TicketStatus.MoreInfo;
        var isAssigned = !string.IsNullOrEmpty(ticket.AssignedTo);
        var isAssignedToMe = isAssigned && ticket.AssignedTo == userId;
        var isResolved = ticket.TicketStatus == TicketStatus.Resolved;
        var isOpen = ticket.TicketStatus is not TicketStatus.Resolved and not TicketStatus.Closed;

        var valid = TicketActivity.None;
        if (isOpen)
        {
            valid |= TicketActivity.ModifyAttachments;
            if (isOwnedByMe || isAssignedToMe)
            {
                valid |= TicketActivity.EditTicketInfo;
            }

            if (isMoreInfo)
            {
                valid |= TicketActivity.SupplyMoreInfo | (isAssignedToMe ? TicketActivity.CancelMoreInfo : TicketActivity.None);
            }
            else
            {
                valid |= TicketActivity.AddComment | (isAssignedToMe ? TicketActivity.Resolve | TicketActivity.RequestMoreInfo : TicketActivity.None);
            }
        }
        else
        {
            valid |= TicketActivity.ReOpen;
        }

        if (isResolved && isOwnedByMe)
        {
            valid |= TicketActivity.Close;
        }

        if (isOpen || isResolved)
        {
            if (!isAssigned)
            {
                valid |= TicketActivity.Assign;
            }
            else if (!isAssignedToMe)
            {
                valid |= TicketActivity.ReAssign;
            }

            if ((isAssignedToMe || isOwnedByMe) && !(isResolved && isOwnedByMe))
            {
                valid |= TicketActivity.ForceClose;
            }

            valid |= isAssignedToMe ? TicketActivity.Pass | TicketActivity.GiveUp : TicketActivity.TakeOver;
        }

        return valid;
    }
}

/// <summary>A user who watches a ticket (<c>dbo.TicketSubscribers</c>, <c>TicketDesk.Domain/Model/TicketSubscriber.cs</c>).</summary>
public sealed class TicketSubscriber
{
    public int TicketId { get; set; }

    public required string SubscriberId { get; init; }
}

/// <summary>A ticket's subscribers to change (roadmap item P-010).</summary>
public interface ITicketSubscriberRepository
{
    /// <summary>True when the ticket exists.</summary>
    Task<bool> TicketExistsAsync(int ticketId, CancellationToken cancellationToken);

    /// <summary>The user's subscription to the ticket, or null.</summary>
    Task<TicketSubscriber?> FindAsync(int ticketId, string subscriberId, CancellationToken cancellationToken);

    void Add(TicketSubscriber subscriber);

    void Remove(TicketSubscriber subscriber);
}

/// <summary>
/// A ticket's text as the page shows it (roadmap item P-010, DEV-11): Markdown rendered to HTML, and every HTML sanitized
/// (<c>TicketExtensions.HtmlDetails</c>, <c>TicketEventExtensions.HtmlComment</c>).
/// </summary>
public interface ITicketTextGateway
{
    /// <summary>The text as sanitized HTML; Markdown when <paramref name="isHtml"/> is false.</summary>
    string ToSafeHtml(string? text, bool isHtml);
}

/// <summary>The files attached to tickets (the original's <c>TicketDeskFileStore</c> on its file system).</summary>
public interface IAttachmentStoreGateway
{
    /// <summary>The names of the files attached to the ticket, none when it has none.</summary>
    IReadOnlyList<string> ListAttachments(int ticketId);
}

/// <summary>Where the API keeps the attached files: its file store folder (roadmap Q-5).</summary>
public sealed record FileStoreSetting(string Path);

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

    public List<TicketSubscriber> TicketSubscribers { get; } = [];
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

    /// <summary>The select lists of the forms (roadmap item P-011); the defaults while none is written.</summary>
    public SelectListSetting SelectLists() =>
        Read<SelectListSetting>(SelectListSettingsJson) ?? JsonSerializer.Deserialize<SelectListSetting>(Default().SelectListSettingsJson!)!;

    /// <summary>What the internal users may set on a ticket; the defaults while none is written.</summary>
    public PermissionsSetting Permissions() =>
        Read<PermissionsSetting>(PermissionsSettingsJson) ?? JsonSerializer.Deserialize<PermissionsSetting>(Default().PermissionsSettingsJson!)!;

    /// <summary>The editor of a ticket's text, <c>summernote</c> unless the settings name another (<c>ClientSettingExtensions.cs:7-19</c>).</summary>
    public string DefaultTextEditorType() =>
        Read<ClientSetting>(ClientSettingsJson)?.Settings?.GetValueOrDefault("DefaultTextEditorType") ?? "summernote";

    private static T? Read<T>(string? json)
        where T : class => string.IsNullOrEmpty(json) ? null : JsonSerializer.Deserialize<T>(json);

    private sealed record SecuritySetting(string[] DefaultNewUserRoles, string? DefaultLogonDomain);

    private sealed record ClientSetting(Dictionary<string, string> Settings);
}

/// <summary>What the internal users may set on a ticket (the original's <c>ApplicaitonSettingsModel/ApplicationPermissionsSetting.cs</c>).</summary>
public sealed record PermissionsSetting(
    bool AllowInternalUsersToEditPriority, bool AllowInternalUsersToEditTags, bool AllowInternalUsersToSetAssigned, bool AllowInternalUsersToSetOwner);

/// <summary>The select lists of the ticket forms (the original's <c>ApplicaitonSettingsModel/ApplicationSelectListSetting.cs</c>).</summary>
public sealed record SelectListSetting(string[] CategoryList, string[] PriorityList, string[] TicketTypesList);

/// <summary>What the new ticket form posts, read (roadmap item P-011): the dates and the durations as values, an empty choice as it came.</summary>
public sealed record NewTicketValues(
    int ProjectId,
    string Title,
    string TicketType,
    string Category,
    string? Priority,
    bool AffectsCustomer,
    DateTimeOffset? DueDate,
    DateTimeOffset? TargetDate,
    DateTimeOffset? ResolutionDate,
    decimal? EstimatedDuration,
    decimal? ActualDuration,
    string? TagList,
    string Details,
    bool IsHtml,
    string? Owner,
    string? AssignedTo);

/// <summary>A new ticket (roadmap item P-011): the domain's part of the original's save of a ticket added.</summary>
public static class NewTickets
{
    /// <summary>
    /// The original's <c>StripHtmlWhenEmpty</c> (<c>Infrastructure/Extensions/SummerNoteStringExtensions.cs:7-19</c>): an HTML text in
    /// which no text is left once its tags, its new lines and its non-breaking spaces are taken out is none.
    /// </summary>
    public static string? StripHtmlWhenEmpty(string? content)
    {
        if (string.IsNullOrEmpty(content))
        {
            return content;
        }

        var text = Tags.Replace(content, string.Empty).ToLowerInvariant();
        return text.Replace("\n", " ", StringComparison.Ordinal).Replace("&nbsp;", " ", StringComparison.Ordinal).Trim().Length > 0 ? content : null;
    }

    /// <summary>The original's <c>TicketTextUtility.GetTicketEventDescription</c>: the event's text with the user's name, when there is one.</summary>
    public static string EventDescription(string template, string? userName) =>
        string.IsNullOrEmpty(userName) ? template : string.Format(System.Globalization.CultureInfo.CurrentCulture, template, userName);

    /// <summary>
    /// The ticket as the original's save adds it (<c>TdDomainContext.PrePopulateNewTicket</c> and <c>PrePopulateModifiedTicket</c>):
    /// owned by the creator unless an owner was chosen, active, every date of the save <paramref name="now"/>, its tags, its create event
    /// described by <paramref name="eventDescription"/>, and its owner and assigned user subscribed.
    /// </summary>
    public static Ticket Create(NewTicketValues values, string userId, DateTimeOffset now, string eventDescription)
    {
        ArgumentNullException.ThrowIfNull(values);
        var owner = NoneWhenEmpty(values.Owner) ?? userId;
        var ticket = new Ticket
        {
            ProjectId = values.ProjectId,
            Title = values.Title,
            TicketType = values.TicketType,
            Category = values.Category,
            Priority = NoneWhenEmpty(values.Priority),
            AffectsCustomer = values.AffectsCustomer,
            DueDate = values.DueDate,
            TargetDate = values.TargetDate,
            ResolutionDate = values.ResolutionDate,
            EstimatedDuration = values.EstimatedDuration,
            ActualDuration = values.ActualDuration,
            TagList = NoneWhenEmpty(values.TagList),
            Details = values.Details,
            IsHtml = values.IsHtml,
            CreatedBy = userId,
            CreatedDate = now,
            Owner = owner,
            AssignedTo = NoneWhenEmpty(values.AssignedTo),
            TicketStatus = TicketStatus.Active,
            CurrentStatusDate = now,
            CurrentStatusSetBy = userId,
            LastUpdateBy = userId,
            LastUpdateDate = now,
        };
        if (ticket.TagList is { } tagList)
        {
            ticket.TicketTags.AddRange(tagList.Split(',').Select(tag => new TicketTag { TagName = tag.Trim() }));
        }

        ticket.TicketEvents.Add(new TicketEvent
        {
            ForActivity = CreatedActivity(owner, userId),
            EventBy = userId,
            EventDate = now,
            EventDescription = eventDescription,
            IsHtml = false,
        });

        // Ticket.EnsureSubscribers: the owner and the assigned user, each once.
        foreach (var subscriber in new[] { ticket.Owner, ticket.AssignedTo }.OfType<string>().Distinct())
        {
            ticket.TicketSubscribers.Add(new TicketSubscriber { SubscriberId = subscriber });
        }

        return ticket;
    }

    /// <summary>Who a new ticket's event is by and for: the activity of a ticket created for <paramref name="owner"/> by <paramref name="userId"/>.</summary>
    public static TicketActivity CreatedActivity(string? owner, string userId) =>
        (NoneWhenEmpty(owner) ?? userId) == userId ? TicketActivity.Create : TicketActivity.CreateOnBehalfOf;

    /// <summary>An empty choice of a form is none, as MVC's binding of an empty value.</summary>
    private static string? NoneWhenEmpty(string? value) => string.IsNullOrEmpty(value) ? null : value;

    /// <summary>A tag of an HTML text (a plain expression: a generated one puts its types outside the module's folders, BR-5).</summary>
    private static readonly System.Text.RegularExpressions.Regex Tags = new("<[^>]*>", System.Text.RegularExpressions.RegexOptions.None, TimeSpan.FromSeconds(1));
}

/// <summary>A ticket added (roadmap item P-011).</summary>
public interface ITicketRepository
{
    void Add(Ticket ticket);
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

    /// <summary>The project the demo data adds beside the Default project.</summary>
    public static Project Project() => new() { ProjectName = "NullSoft", ProjectDescription = "NullSoft Rocks" };

    /// <summary>
    /// The demo tickets, in the order the original adds them, in <paramref name="project"/>, dated from <paramref name="now"/> (the
    /// server's local time) and each created by an event described as <paramref name="createdDescription"/>.
    /// </summary>
    public static IReadOnlyList<Ticket> Tickets(Project project, DateTimeOffset now, string createdDescription)
    {
        var tickets = new List<Ticket> { NewTicket(project, "Test Unassigned Ticket", "Problem", "Hardware", RegularUser, null, TicketStatus.Active, now, now, now, createdDescription) };
        string[] titles =
            ["A", "B", "C", "D", "E", "F", "G", "H", "I", "J", "K", "L", "M", "N", "O", "P", "Q", "R", "A1", "B1", "C1", "D1", "E1", "F1", "G1", "H1", "I1", "J1", "K1", "L1", "M1", "N1", "O1", "P1", "Q1", "R1"];
        var n = 0;
        foreach (var title in titles)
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

    /// <summary>The project with the lowest id, the one the original's <c>Projects.First()</c> finds; it fails as that does when there is none.</summary>
    Task<Project> FirstProjectAsync(CancellationToken cancellationToken);

    void Add(Project project);

    void Add(Ticket ticket);

    void Add(ApplicationSetting settings);
}
