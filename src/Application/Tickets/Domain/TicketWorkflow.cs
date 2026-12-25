namespace Deskizr.Application.Tickets.Domain;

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
    /// What every activity adds: its event, what the save adds to a changed ticket (<see cref="MarkUpdated"/>), and the event's notifications
    /// to the ticket's subscribers.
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
        MarkUpdated(ticket, userId, now, ownerBefore, assignedBefore);
        ticket.TicketEvents[^1].CreateSubscriberEventNotifications(ticket.TicketSubscribers);
    }

    /// <summary>
    /// A ticket of a deleted project moved to another (roadmap item P-018, <c>ProjectSettingsController.cs:74-79</c>), with what the save adds
    /// to a changed ticket; no event is written, so nobody is notified.
    /// </summary>
    public static void MoveToProject(Ticket ticket, int projectId, string userId, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(ticket);
        ticket.ProjectId = projectId;
        MarkUpdated(ticket, userId, now, ticket.Owner, ticket.AssignedTo);
    }

    /// <summary>
    /// What the original's save adds to every changed ticket: who updated it and when (<c>TdDomainContext.PrePopulateModifiedTicket</c>), and
    /// the owner, the assignee, and the owner and the assignee before when they changed, subscribed once each (<c>Ticket.EnsureSubscribers</c>).
    /// </summary>
    private static void MarkUpdated(Ticket ticket, string userId, DateTimeOffset now, string ownerBefore, string? assignedBefore)
    {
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
