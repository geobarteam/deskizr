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

/// <summary>Who performs an activity: the user and the user's role.</summary>
public sealed record TicketActivityUser(string Id, bool IsAdministrator, bool IsHelpDeskUser);

/// <summary>What an activity's form sends: the comment, the user and the priority chosen, whether the ticket is reactivated.</summary>
public sealed record TicketActivityChange(string? Comment, string? AssignedTo, string? Priority, bool Reactivate);

/// <summary>The description of an activity's event: the activity recorded, the priority when it changed, the user assigned.</summary>
public delegate string DescribeTicketActivity(TicketActivity activity, string? newPriority, string? assignedTo);

/// <summary>
/// The ticket workflow (roadmap item P-012): the original's <c>TicketActionManager</c> (<c>TicketDesk.Domain/TicketActionManager.cs</c>) for
/// the activities on a saved ticket but Edit (P-013), Edit Attachments (P-015) recording its event only, with what the original's save adds to a changed ticket
/// (<c>TdDomainContext.PrePopulateModifiedTicket</c>, <c>Ticket.EnsureSubscribers</c>). Each event notifies the ticket's subscribers (P-014).
/// </summary>
public static class TicketWorkflow
{
    /// <summary>The activities this item ports, in the order of their flags.</summary>
    public static IReadOnlyList<TicketActivity> Activities { get; } =
    [
        TicketActivity.AddComment, TicketActivity.SupplyMoreInfo, TicketActivity.CancelMoreInfo, TicketActivity.RequestMoreInfo, TicketActivity.TakeOver,
        TicketActivity.Resolve, TicketActivity.Assign, TicketActivity.ReAssign, TicketActivity.Pass, TicketActivity.Close, TicketActivity.ReOpen,
        TicketActivity.GiveUp, TicketActivity.ForceClose, TicketActivity.ModifyAttachments,
    ];

    private const TicketActivity CommentRequired =
        TicketActivity.AddComment | TicketActivity.SupplyMoreInfo | TicketActivity.RequestMoreInfo | TicketActivity.Resolve | TicketActivity.ReOpen |
        TicketActivity.GiveUp | TicketActivity.ForceClose;

    /// <summary>Whether the activity's form requires a comment (<c>CommentRequired</c> on <c>TicketActivity</c>; the original checks it only in the form).</summary>
    public static bool IsCommentRequired(TicketActivity activity) => CommentRequired.HasFlag(activity);

    /// <summary>
    /// Performs the activity as <paramref name="user"/> at <paramref name="now"/>: false, and nothing changed, when the ticket's state and the
    /// user's role do not allow it (<c>CheckSecurity</c>); otherwise the ticket changed, its event added and described by
    /// <paramref name="describe"/>, who updated it and set its status, and its owner and assignees subscribed. Assign, Re-assign or Pass to
    /// the user is Take Over (<c>ChangeAssignment</c>).
    /// </summary>
    public static bool Perform(Ticket ticket, TicketActivity activity, TicketActivityChange change, TicketActivityUser user, DateTimeOffset now, DescribeTicketActivity describe)
    {
        ArgumentNullException.ThrowIfNull(ticket);
        ArgumentNullException.ThrowIfNull(change);
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(describe);
        var recorded = activity is TicketActivity.Assign or TicketActivity.ReAssign or TicketActivity.Pass && change.AssignedTo == user.Id ? TicketActivity.TakeOver : activity;
        if (!TicketActivities.ValidFor(ticket, user.Id, user.IsAdministrator, user.IsHelpDeskUser, isInternalUser: true).Contains(recorded))
        {
            return false;
        }

        var status = ticket.TicketStatus;
        var assignedBefore = ticket.AssignedTo;
        string? newPriority = null;
        string? assignedName = null;
        switch (recorded)
        {
            case TicketActivity.SupplyMoreInfo when change.Reactivate:
            case TicketActivity.CancelMoreInfo:
                ticket.TicketStatus = TicketStatus.Active;
                break;
            case TicketActivity.RequestMoreInfo:
                ticket.TicketStatus = TicketStatus.MoreInfo;
                break;
            case TicketActivity.Resolve:
                ticket.TicketStatus = TicketStatus.Resolved;
                break;
            case TicketActivity.Close:
            case TicketActivity.ForceClose:
                ticket.TicketStatus = TicketStatus.Closed;
                break;
            case TicketActivity.ReOpen:
                ticket.AssignedTo = null;
                ticket.TicketStatus = TicketStatus.Active;
                break;
            case TicketActivity.GiveUp:
                ticket.AssignedTo = null;
                break;
            case TicketActivity.TakeOver:
                ticket.AssignedTo = user.Id;
                newPriority = ChangePriority(ticket, change.Priority);
                break;
            case TicketActivity.Assign:
            case TicketActivity.ReAssign:
            case TicketActivity.Pass:
                ticket.AssignedTo = change.AssignedTo;
                newPriority = ChangePriority(ticket, change.Priority);
                assignedName = change.AssignedTo;
                break;
        }

        Record(ticket, recorded, change.Comment, user.Id, now, describe(recorded, newPriority, assignedName), ticket.Owner, assignedBefore);
        if (ticket.TicketStatus != status)
        {
            ticket.CurrentStatusDate = now;
            ticket.CurrentStatusSetBy = user.Id;
        }

        return true;
    }

    /// <summary>
    /// What every activity adds: its event, who updated the ticket and when (<c>TdDomainContext.PrePopulateModifiedTicket</c>), and the
    /// owner, the assignee, and the owner and the assignee before when they changed, subscribed once each (<c>Ticket.EnsureSubscribers</c>).
    /// </summary>
    private static void Record(
        Ticket ticket, TicketActivity activity, string? comment, string userId, DateTimeOffset now, string description, string ownerBefore, string? assignedBefore)
    {
        ticket.TicketEvents.Add(new TicketEvent
        {
            TicketId = ticket.TicketId,
            ForActivity = activity,
            Comment = comment,
            EventBy = userId,
            EventDate = now,
            EventDescription = description,
            IsHtml = false,
        });
        ticket.LastUpdateBy = userId;
        ticket.LastUpdateDate = now;
        var subscribers = new[]
        {
            ticket.Owner, ticket.AssignedTo, ticket.Owner == ownerBefore ? null : ownerBefore, ticket.AssignedTo == assignedBefore ? null : assignedBefore,
        };
        foreach (var subscriber in subscribers.OfType<string>())
        {
            if (ticket.TicketSubscribers.TrueForAll(found => found.SubscriberId != subscriber))
            {
                ticket.TicketSubscribers.Add(new TicketSubscriber { TicketId = ticket.TicketId, SubscriberId = subscriber });
            }
        }

        ticket.TicketEvents[^1].CreateSubscriberEventNotifications(ticket.TicketSubscribers);
    }

    /// <summary>
    /// Edit (roadmap item P-013), the original's <c>TicketActionManager.EditTicketInfo</c> (<c>TicketActionManager.cs:113-230</c>) as
    /// <paramref name="user"/> at <paramref name="now"/>, with what its save adds and checks: refused, and nothing changed, where the ticket's
    /// state and the user's role do not allow it; otherwise each value that differs set, and listed after the comment in the original's
    /// order: the priority and the tags only for the help desk or with their permission, the owner only for the help desk; the dates
    /// compared as the form shows them and set only when they read as dates in <paramref name="culture"/>. Invalid where the original's
    /// save fails: a value its entity validation refuses, a project that does not exist, a tag list changed to none.
    /// </summary>
    public static TicketEditOutcome Edit(
        Ticket ticket, TicketEdit edit, string? comment, TicketActivityUser user, PermissionsSetting permissions, DateTimeOffset now, TicketEditTexts texts,
        Func<string?, string?> userName, System.Globalization.CultureInfo culture, string description)
    {
        ArgumentNullException.ThrowIfNull(ticket);
        ArgumentNullException.ThrowIfNull(edit);
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(permissions);
        ArgumentNullException.ThrowIfNull(texts);
        ArgumentNullException.ThrowIfNull(userName);
        if (!TicketActivities.ValidFor(ticket, user.Id, user.IsAdministrator, user.IsHelpDeskUser, isInternalUser: true).Contains(TicketActivity.EditTicketInfo))
        {
            return TicketEditOutcome.Refused;
        }

        var isHelpDesk = user.IsAdministrator || user.IsHelpDeskUser;
        var lines = new System.Text.StringBuilder(comment).Append(NewLine).Append("<dl><dt>").Append(NewLine).Append(texts.Changes).Append(NewLine).Append("</dt>").Append(NewLine);
        void Line(string name) => lines.Append("<dd>    ").Append(name).Append("</dd>").Append(NewLine);
        void FromTo(string name, object? from, object? to) => Line(string.Format(culture, texts.FromTo, name, from, to));

        var ownerBefore = ticket.Owner;
        var assignedBefore = ticket.AssignedTo;
        var tagsChanged = false;
        if (ticket.Title != edit.Title)
        {
            Line(texts.Title);
            ticket.Title = edit.Title!;
        }

        if (ticket.ProjectId != edit.ProjectId)
        {
            if (edit.ProjectName is null)
            {
                return TicketEditOutcome.Invalid;
            }

            FromTo(texts.Project, ticket.Project?.ProjectName, edit.ProjectName);
            ticket.ProjectId = edit.ProjectId;
        }

        if (ticket.Details != edit.Details)
        {
            Line(texts.Details);
            ticket.Details = edit.Details!;
        }

        if ((isHelpDesk || permissions.AllowInternalUsersToEditTags) && ticket.TagList != edit.TagList)
        {
            Line(texts.Tags);
            ticket.TagList = edit.TagList;
            tagsChanged = true;
        }

        if ((isHelpDesk || permissions.AllowInternalUsersToEditPriority) && ticket.Priority != edit.Priority)
        {
            FromTo(texts.Priority, ticket.Priority, edit.Priority);
            ticket.Priority = edit.Priority;
        }

        ticket.DueDate = EditDate(ticket.DueDate, edit.DueDate, texts.DueDate, culture, FromTo);
        ticket.TargetDate = EditDate(ticket.TargetDate, edit.TargetDate, texts.TargetDate, culture, FromTo);
        ticket.ResolutionDate = EditDate(ticket.ResolutionDate, edit.ResolutionDate, texts.ResolutionDate, culture, FromTo);
        if (ticket.TicketType != edit.TicketType)
        {
            FromTo(texts.TicketType, ticket.TicketType, edit.TicketType);
            ticket.TicketType = edit.TicketType!;
        }

        if (ticket.Category != edit.Category)
        {
            FromTo(texts.Category, ticket.Category, edit.Category);
            ticket.Category = edit.Category!;
        }

        if (ticket.EstimatedDuration != edit.EstimatedDuration)
        {
            FromTo(texts.EstimatedDuration, ticket.EstimatedDuration, edit.EstimatedDuration);
            ticket.EstimatedDuration = edit.EstimatedDuration;
        }

        if (ticket.ActualDuration != edit.ActualDuration)
        {
            FromTo(texts.ActualDuration, ticket.ActualDuration, edit.ActualDuration);
            ticket.ActualDuration = edit.ActualDuration;
        }

        if (isHelpDesk && ticket.Owner != edit.Owner)
        {
            FromTo(texts.Owner, userName(ticket.Owner), userName(edit.Owner));
            ticket.Owner = edit.Owner!;
        }

        if (!IsValid(ticket) || (tagsChanged && ticket.TagList is null))
        {
            return TicketEditOutcome.Invalid;
        }

        if (tagsChanged)
        {
            // TdDomainContext.cs:336-350 as it runs: the rows of tags no longer listed go, and each row still listed gets a second one.
            var names = ticket.TagList!.Split(',');
            var kept = ticket.TicketTags.Where(tag => names.Contains(tag.TagName)).ToArray();
            ticket.TicketTags.RemoveAll(tag => !kept.Contains(tag));
            ticket.TicketTags.AddRange(names.Where(name => kept.Any(tag => tag.TagName == name)).Select(name => new TicketTag { TagName = name, TicketId = ticket.TicketId }));
        }

        lines.Append("</dl>").Append(NewLine);
        Record(ticket, TicketActivity.EditTicketInfo, lines.ToString(), user.Id, now, description, ownerBefore, assignedBefore);
        return TicketEditOutcome.Done;
    }

    /// <summary>A date as Edit's form shows it and compares it: the short date of the date's own day in the culture, empty for none.</summary>
    public static string ShortDate(DateTimeOffset? date, System.Globalization.CultureInfo culture) =>
        date?.Date.ToString("d", culture) ?? string.Empty;

    /// <summary>The lines of the original's text: Windows's, whatever the server's.</summary>
    private const string NewLine = "\r\n";

    /// <summary>
    /// One date of Edit (<c>Ticket.DueDateAsString</c> and the two like it): listed when the text differs from the date as the form shows it;
    /// then none for an empty text, the date read for one that reads as a date, and the date kept otherwise.
    /// </summary>
    private static DateTimeOffset? EditDate(DateTimeOffset? date, string? text, string name, System.Globalization.CultureInfo culture, Action<string, object?, object?> fromTo)
    {
        var shown = ShortDate(date, culture);
        if (shown == text)
        {
            return date;
        }

        fromTo(name, shown, text);
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        return DateTime.TryParse(text, culture, System.Globalization.DateTimeStyles.None, out var read) ? new DateTimeOffset(read) : date;
    }

    /// <summary>What the original's entity validation checks of the values Edit changes (<c>TicketDesk.Domain/Model/Ticket.cs</c>'s attributes).</summary>
    private static bool IsValid(Ticket ticket) =>
        Required(ticket.Title, 500) && Required(ticket.TicketType, 50) && Required(ticket.Category, 50) && Required(ticket.Details, int.MaxValue) &&
        Required(ticket.Owner, 256) && (ticket.Priority?.Length ?? 0) <= 25 && (ticket.TagList?.Length ?? 0) <= 100;

    private static bool Required(string? value, int maximumLength) => !string.IsNullOrWhiteSpace(value) && value.Length <= maximumLength;

    /// <summary>A priority chosen is set; the event names it only when it changed the ticket's.</summary>
    private static string? ChangePriority(Ticket ticket, string? priority)
    {
        if (string.IsNullOrEmpty(priority) || ticket.Priority == priority)
        {
            return null;
        }

        ticket.Priority = priority;
        return priority;
    }
}

/// <summary>What Edit's form sends, read: the project with its name (null for one that does not exist), the durations as numbers.</summary>
public sealed record TicketEdit(
    int ProjectId,
    string? ProjectName,
    string? Title,
    string? TicketType,
    string? Category,
    string? Priority,
    string? TagList,
    string? DueDate,
    string? TargetDate,
    string? ResolutionDate,
    decimal? EstimatedDuration,
    decimal? ActualDuration,
    string? Details,
    string? Owner);

/// <summary>The words of Edit's list of changes: its title, the line of a change from one value to another, and each field's name.</summary>
public sealed record TicketEditTexts(
    string Changes,
    string FromTo,
    string Title,
    string Project,
    string Details,
    string Tags,
    string Priority,
    string DueDate,
    string TargetDate,
    string ResolutionDate,
    string TicketType,
    string Category,
    string EstimatedDuration,
    string ActualDuration,
    string Owner);

/// <summary>What Edit did: done, refused where the ticket and the role do not allow it, or invalid where the original's save fails.</summary>
public enum TicketEditOutcome
{
    Done,
    Refused,
    Invalid,
}

/// <summary>An activity of the workflow by its name in an address, as the original's routes and buttons name it.</summary>
public static class TicketActivityNames
{
    /// <summary>The activity of the workflow, or Edit (P-013), named <paramref name="name"/>, exactly; false for any other name.</summary>
    public static bool TryParse(string? name, out TicketActivity activity)
    {
        activity = TicketWorkflow.Activities.Append(TicketActivity.EditTicketInfo).FirstOrDefault(found => found.ToString() == name);
        return activity != TicketActivity.None;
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

/// <summary>
/// The files attached to tickets (the original's <c>TicketDeskFileStore</c> on its file system): a ticket's files in its own folder, the
/// files uploaded to a form pending under the form's temporary id until the ticket is saved. Every file name is a plain one
/// (<see cref="TicketAttachments.IsPlainFileName"/>), checked by the caller.
/// </summary>
public interface IAttachmentStoreGateway
{
    /// <summary>The names of the files attached to the ticket, none when it has none.</summary>
    IReadOnlyList<string> ListAttachments(int ticketId);

    /// <summary>The files attached to the ticket with their sizes, by name.</summary>
    IReadOnlyList<(string Name, long Size)> ListAttachmentSizes(int ticketId);

    /// <summary>The file attached to the ticket, open to read, or null when there is none.</summary>
    Stream? OpenAttachment(int ticketId, string fileName);

    /// <summary>Stores the file as pending under the form's temporary id, replacing one of the same name.</summary>
    Task SavePendingAsync(Guid tempId, string fileName, byte[] content, CancellationToken cancellationToken);

    /// <summary>Deletes the pending file, when there is one.</summary>
    void DeletePending(Guid tempId, string fileName);

    /// <summary>Deletes the file attached to the ticket, when there is one.</summary>
    void DeleteAttachment(int ticketId, string fileName);

    /// <summary>
    /// Moves every pending file of the form to the ticket's folder, under a free name (<see cref="TicketAttachments.FreeName"/>); answers the
    /// names they were uploaded under.
    /// </summary>
    IReadOnlyList<string> CommitPending(Guid tempId, int ticketId);
}

/// <summary>Where the API keeps the attached files: its file store folder (roadmap Q-5).</summary>
public sealed record FileStoreSetting(string Path);

/// <summary>
/// The attachments' rules (roadmap item P-015): which file names the store takes (DEV-35), the files Edit Attachments removes, the name a
/// file gets where the ticket has one already (<c>TicketDeskFileStorage.MoveFile</c>), and the comment of Edit Attachments' event
/// (<c>TicketActivityController.ModifyAttachments</c>).
/// </summary>
public static class TicketAttachments
{
    /// <summary>The line end of the original's <c>StringBuilder.AppendLine</c> on its Windows server, whatever the API runs on.</summary>
    private const string NewLine = "\r\n";

    /// <summary>
    /// DEV-35: a plain file name: not blank, not <c>.</c> or <c>..</c>, without a folder separator of either kind and without a character
    /// the file system refuses; any other name could reach outside its folder.
    /// </summary>
    public static bool IsPlainFileName(string? name) =>
        !string.IsNullOrWhiteSpace(name)
        && name is not "." and not ".."
        && name.IndexOfAny(['/', '\\']) < 0
        && name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0;

    /// <summary>The attached files the form removed: the names between its commas, none for nothing (<c>deleteFiles.Split(',')</c>).</summary>
    public static IReadOnlyList<string> RemovedFiles(string? deleteFiles) =>
        string.IsNullOrEmpty(deleteFiles) ? [] : deleteFiles.Split(',');

    /// <summary>The name itself when free, otherwise the first <c>name(n).ext</c> that is (<c>TicketDeskFileStorage.cs:58-66</c>).</summary>
    public static string FreeName(string name, Func<string, bool> isTaken)
    {
        ArgumentNullException.ThrowIfNull(isTaken);
        var candidate = name;
        var count = 1;
        while (isTaken(candidate))
        {
            candidate = $"{Path.GetFileNameWithoutExtension(name)}({count++}){Path.GetExtension(name)}";
        }

        return candidate;
    }

    /// <summary>
    /// Edit Attachments' comment (<c>TicketActivityController.cs:169-200</c>): the comment as written, then the list of the removed files and
    /// the list of the new ones, each only when it names a file, as the original's <c>StringBuilder</c> writes them.
    /// </summary>
    public static string ModifiedComment(string? comment, IReadOnlyList<string> removed, IReadOnlyList<string> added, string removedTitle, string addedTitle)
    {
        ArgumentNullException.ThrowIfNull(removed);
        ArgumentNullException.ThrowIfNull(added);
        var text = new System.Text.StringBuilder(comment);
        foreach (var (files, title) in new[] { (removed, removedTitle), (added, addedTitle) }.Where(list => list.Item1.Count > 0))
        {
            text.Append(NewLine).Append("<dl><dt>").Append(NewLine).Append(title).Append(NewLine).Append("</dt>").Append(NewLine);
            foreach (var file in files)
            {
                text.Append("<dd>    ").Append(file).Append("</dd>").Append(NewLine);
            }

            text.Append("</dl>").Append(NewLine);
        }

        return text.ToString();
    }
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

    public List<TicketEventNotification> TicketEventNotifications { get; } = [];

    /// <summary>
    /// One notification per subscriber of the ticket (roadmap item P-014, <c>TicketEvent.CreateSubscriberEventNotifications</c>): new and
    /// unread for every subscriber but the user who wrote the event, read and not new for that user.
    /// </summary>
    public void CreateSubscriberEventNotifications(IEnumerable<TicketSubscriber> subscribers)
    {
        ArgumentNullException.ThrowIfNull(subscribers);
        foreach (var subscriber in subscribers)
        {
            var isSubscriberEvent = EventBy == subscriber.SubscriberId;
            TicketEventNotifications.Add(new TicketEventNotification
            {
                TicketId = TicketId,
                SubscriberId = subscriber.SubscriberId,
                IsNew = !isSubscriberEvent,
                IsRead = isSubscriberEvent,
            });
        }
    }
}

/// <summary>
/// An event's notification of one subscriber (<c>dbo.TicketEventNotifications</c>, <c>TicketDesk.Domain/Model/TicketEventNotification.cs</c>):
/// the new and read markers.
/// </summary>
public sealed class TicketEventNotification
{
    public int TicketId { get; set; }

    public int EventId { get; set; }

    public required string SubscriberId { get; init; }

    public bool IsNew { get; set; }

    public bool IsRead { get; set; }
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
        ClientSettingsJson = JsonSerializer.Serialize(new ClientSetting([]), Json),
    };

    /// <summary>The select lists of the forms (roadmap item P-011); the defaults while none is written.</summary>
    public SelectListSetting SelectLists() =>
        Read<SelectListSetting>(SelectListSettingsJson) ?? JsonSerializer.Deserialize<SelectListSetting>(Default().SelectListSettingsJson!)!;

    /// <summary>What the internal users may set on a ticket; the defaults while none is written.</summary>
    public PermissionsSetting Permissions() =>
        Read<PermissionsSetting>(PermissionsSettingsJson) ?? JsonSerializer.Deserialize<PermissionsSetting>(Default().PermissionsSettingsJson!)!;

    /// <summary>The editor of a ticket's text, <c>summernote</c> unless the settings name another (<c>ClientSettingExtensions.cs:7-19</c>).</summary>
    public string DefaultTextEditorType() =>
        Read<ClientSetting>(ClientSettingsJson)?.Settings?.GetValueOrDefault(EditorKey) ?? "summernote";

    /// <summary>The root of the links in the ticket e-mail, empty unless the settings name one (<c>ClientSettingExtensions.cs:12-15</c>).</summary>
    public string DefaultSiteRootUrl() =>
        Read<ClientSetting>(ClientSettingsJson)?.Settings?.GetValueOrDefault("DefaultSiteRootUrl") ?? string.Empty;

    /// <summary>
    /// The roles a registered user gets, as stored, and TdPendingUsers after them when they lack it: the original's setter adds it whenever
    /// the list is set, on its read as on its save (<c>ApplicaitonSettingsModel/ApplicationSecuritySetting.cs:41-52</c>).
    /// </summary>
    public IReadOnlyList<string> DefaultNewUserRoles() => WithPendingUsers(Read<SecuritySetting>(SecuritySettingsJson)?.DefaultNewUserRoles ?? []);

    /// <summary>
    /// The application settings page saved (roadmap item P-019; the original's <c>ApplicationSettingsController.Index</c> post): the
    /// permissions, the lists and the default roles replaced, TdPendingUsers always among the roles; the text editor set beside the other
    /// client settings, which stay; the default logon domain, no longer on the page (DEV-8), kept as stored.
    /// </summary>
    public void Change(PermissionsSetting permissions, SelectListSetting lists, IEnumerable<string> defaultNewUserRoles, string? defaultTextEditorType)
    {
        ArgumentNullException.ThrowIfNull(defaultNewUserRoles);
        PermissionsSettingsJson = JsonSerializer.Serialize(permissions, Json);
        SelectListSettingsJson = JsonSerializer.Serialize(lists, Json);
        SecuritySettingsJson = JsonSerializer.Serialize(
            new SecuritySetting([.. WithPendingUsers(defaultNewUserRoles)], Read<SecuritySetting>(SecuritySettingsJson)?.DefaultLogonDomain), Json);
        var client = Read<ClientSetting>(ClientSettingsJson)?.Settings ?? [];
        client[EditorKey] = defaultTextEditorType;
        ClientSettingsJson = JsonSerializer.Serialize(new ClientSetting(client), Json);
    }

    /// <summary>
    /// The push notification settings page's site root URL saved (roadmap item P-023, <c>PushNotificationSettingsController.cs:63</c>): its
    /// last slashes cut, an empty one stored empty, beside the other client settings, which stay.
    /// </summary>
    public void ChangeSiteRootUrl(string? siteRootUrl)
    {
        var client = Read<ClientSetting>(ClientSettingsJson)?.Settings ?? [];
        client["DefaultSiteRootUrl"] = (siteRootUrl ?? string.Empty).TrimEnd('/');
        ClientSettingsJson = JsonSerializer.Serialize(new ClientSetting(client), Json);
    }

    private const string EditorKey = "DefaultTextEditorType";

    private const string PendingUsers = "TdPendingUsers";

    private static List<string> WithPendingUsers(IEnumerable<string> roles)
    {
        var list = roles.ToList();
        if (!list.Contains(PendingUsers))
        {
            list.Add(PendingUsers);
        }

        return list;
    }

    private static T? Read<T>(string? json)
        where T : class => string.IsNullOrEmpty(json) ? null : JsonSerializer.Deserialize<T>(json);

    private sealed record SecuritySetting(string[] DefaultNewUserRoles, string? DefaultLogonDomain);

    private sealed record ClientSetting(Dictionary<string, string?> Settings);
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

        ticket.TicketEvents[0].CreateSubscriberEventNotifications(ticket.TicketSubscribers);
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

/// <summary>A ticket added (roadmap item P-011), or one changed by an activity (P-012).</summary>
public interface ITicketRepository
{
    void Add(Ticket ticket);

    /// <summary>The ticket with its subscribers, its tags and its project, to change; null when it does not exist.</summary>
    Task<Ticket?> FindAsync(int ticketId, CancellationToken cancellationToken);

    /// <summary>The name of the project, null for one that does not exist (P-013).</summary>
    Task<string?> ProjectNameAsync(int projectId, CancellationToken cancellationToken);

    /// <summary>The application settings, the defaults while none are written (P-013).</summary>
    Task<ApplicationSetting> SettingsAsync(CancellationToken cancellationToken);
}

/// <summary>
/// The culture of the server's own thread, which the original's model binding reads a posted number in (MVC binds an action's parameters
/// before its localization filter sets the visitor's culture): Edit's durations (P-013).
/// </summary>
public sealed record ServerCultureSetting(System.Globalization.CultureInfo Culture);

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

/// <summary>What the application settings page needs from the data store (roadmap item P-019).</summary>
public interface IApplicationSettingRepository
{
    /// <summary>TicketDesk's settings, tracked, or null when none are stored.</summary>
    Task<ApplicationSetting?> FindAsync(CancellationToken cancellationToken);

    void Add(ApplicationSetting settings);
}
