using System.Globalization;
using Deskizr.Application.Tickets.Domain;
using Shouldly;

namespace Deskizr.Test.Unit.Tickets;

/// <summary>
/// P-013: what Edit does to a ticket (the original's <c>TicketActionManager.EditTicketInfo</c>, <c>TicketDesk.Domain/TicketActionManager.cs:113-230</c>)
/// and what the save adds (<c>TdDomainContext.PrePopulateModifiedTicket</c>: the tags' rows, the subscribers; the entity's validation):
/// each field changed set and listed, the priority and the tags only as the role and the permissions allow, the owner only by the help desk.
/// </summary>
public sealed class TicketEditTests
{
    private const string Me = "me";
    private const string Owner = "owner";
    private const string NewLine = "\r\n";

    private static readonly DateTimeOffset s_now = new(2026, 12, 13, 10, 30, 0, TimeSpan.FromHours(1));
    private static readonly CultureInfo s_enUs = CultureInfo.GetCultureInfo("en-US");
    private static readonly PermissionsSetting s_none = new(false, false, false, false);
    private static readonly PermissionsSetting s_all = new(true, true, true, true);

    private static readonly TicketEditTexts s_texts = new(
        "Changes:", "{0}: from \"{1}\" to \"{2}\"", "Title", "Project", "Details", "Tags", "Priority", "Due Date", "Target Date", "Resolution Date", "Type", "Category",
        "Estimated Duration", "Actual Duration", "Owner");

    public static TheoryData<string, string> Lines => new()
    {
        // the field changed, its line
        { "Title", "<dd>    Title</dd>" },
        { "Project", "<dd>    Project: from \"Default\" to \"NullSoft\"</dd>" },
        { "Details", "<dd>    Details</dd>" },
        { "Tags", "<dd>    Tags</dd>" },
        { "Priority", "<dd>    Priority: from \"Low\" to \"High\"</dd>" },
        { "DueDate", "<dd>    Due Date: from \"12/1/2026\" to \"12/24/2026\"</dd>" },
        { "TargetDate", "<dd>    Target Date: from \"\" to \"12/24/2026\"</dd>" },
        { "ResolutionDate", "<dd>    Resolution Date: from \"\" to \"12/24/2026\"</dd>" },
        { "TicketType", "<dd>    Type: from \"Problem\" to \"Request\"</dd>" },
        { "Category", "<dd>    Category: from \"Software\" to \"Network\"</dd>" },
        { "EstimatedDuration", "<dd>    Estimated Duration: from \"2.50\" to \"3\"</dd>" },
        { "ActualDuration", "<dd>    Actual Duration: from \"\" to \"1.5\"</dd>" },
        { "Owner", "<dd>    Owner: from \"Owner Name\" to \"My Name\"</dd>" },
    };

    /// <summary>Each field changed alone is set, and the event lists it alone after the comment and the title of the list.</summary>
    [Theory]
    [Trait("Item", "P-013")]
    [MemberData(nameof(Lines))]
    public void Each_field_changed_is_set_and_listed(string field, string line)
    {
        var ticket = NewTicket();

        var outcome = Edit(ticket, Change(Unchanged(), field), new TicketActivityUser(Me, false, true), s_none);

        outcome.ShouldBe(TicketEditOutcome.Done);
        var ticketEvent = ticket.TicketEvents.Single();
        ticketEvent.Comment.ShouldBe($"A note.{NewLine}<dl><dt>{NewLine}Changes:{NewLine}</dt>{NewLine}{line}{NewLine}</dl>{NewLine}");
        (ticketEvent.ForActivity, ticketEvent.EventBy, ticketEvent.EventDate, ticketEvent.EventDescription, ticketEvent.IsHtml)
            .ShouldBe((TicketActivity.EditTicketInfo, Me, s_now, "modified ticket", false));
        Value(ticket, field).ShouldBe(Value(Changed(), field));
        (ticket.LastUpdateBy, ticket.LastUpdateDate).ShouldBe((Me, s_now));
    }

    /// <summary>Nothing changed: the event holds the comment and an empty list; no comment, the list alone after a new line.</summary>
    [Theory]
    [Trait("Item", "P-013")]
    [InlineData("A note.", "A note.\r\n<dl><dt>\r\nChanges:\r\n</dt>\r\n</dl>\r\n")]
    [InlineData(null, "\r\n<dl><dt>\r\nChanges:\r\n</dt>\r\n</dl>\r\n")]
    public void Values_as_they_are_are_listed_as_no_change(string? comment, string expected)
    {
        var ticket = NewTicket();

        TicketWorkflow.Edit(ticket, Unchanged(), comment, new TicketActivityUser(Me, false, true), s_none, s_now, s_texts, Name, s_enUs, "modified ticket");

        ticket.TicketEvents.Single().Comment.ShouldBe(expected);
        (ticket.Title, ticket.Priority, ticket.TagList, ticket.DueDate).ShouldBe(("Old title", "Low", "test,moretest", (DateTimeOffset?)new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.FromHours(1))));
    }

    /// <summary>
    /// The priority and the tags change for the help desk (administrators included), and for an internal user only with their permission;
    /// the owner only for the help desk, whatever the permissions say (<c>TicketActionManager.cs:163-172, 220-224</c>).
    /// </summary>
    [Theory]
    [Trait("Item", "P-013")]
    [InlineData(false, false, false, "Low|test,moretest|owner")]
    [InlineData(false, false, true, "High|printer|owner")]
    [InlineData(false, true, false, "High|printer|me")]
    [InlineData(true, false, false, "High|printer|me")]
    public void The_role_and_the_permissions_decide_what_changes(bool isAdministrator, bool isHelpDeskUser, bool permitted, string expected)
    {
        var ticket = NewTicket();
        ticket.AssignedTo = Me;

        Edit(ticket, Unchanged() with { Priority = "High", TagList = "printer", Owner = Me }, new TicketActivityUser(Me, isAdministrator, isHelpDeskUser), permitted ? s_all : s_none)
            .ShouldBe(TicketEditOutcome.Done);

        $"{ticket.Priority}|{ticket.TagList}|{ticket.Owner}".ShouldBe(expected);
    }

    /// <summary>
    /// The tags' rows as the original's save leaves them (<c>TdDomainContext.cs:336-350</c>): a row whose tag is no longer listed goes, a tag
    /// still listed gets a second row, a tag added gets none; an empty list leaves no row.
    /// </summary>
    [Theory]
    [Trait("Item", "P-013")]
    [InlineData("test,printer", "test,test")]
    [InlineData("moretest,test", "moretest,moretest,test,test")]
    [InlineData("", "")]
    public void The_tags_rows_follow_the_original_save(string tagList, string rows)
    {
        var ticket = NewTicket();

        Edit(ticket, Unchanged() with { TagList = tagList }, new TicketActivityUser(Me, false, true), s_none);

        string.Join(',', ticket.TicketTags.Select(tag => tag.TagName).Order(StringComparer.Ordinal)).ShouldBe(rows);
    }

    /// <summary>The owner, the old owner and the assignee are subscribed, each once (<c>Ticket.EnsureSubscribers</c> with <c>PreviousOwner</c>).</summary>
    [Fact]
    [Trait("Item", "P-013")]
    public void The_new_owner_the_old_owner_and_the_assignee_are_subscribed()
    {
        var ticket = NewTicket();
        ticket.AssignedTo = "assignee";
        ticket.TicketSubscribers.Add(new TicketSubscriber { SubscriberId = Owner });

        Edit(ticket, Unchanged() with { Owner = Me }, new TicketActivityUser("assignee", false, true), s_none).ShouldBe(TicketEditOutcome.Done);

        ticket.TicketSubscribers.Select(subscriber => subscriber.SubscriberId).ShouldBe([Owner, Me, "assignee"]);
    }

    /// <summary>A date that is none is listed as typed and leaves the date as it was (<c>Ticket.DueDateAsString</c>'s setter); an empty one clears it.</summary>
    [Theory]
    [Trait("Item", "P-013")]
    [InlineData("soon", "<dd>    Due Date: from \"12/1/2026\" to \"soon\"</dd>", true)]
    [InlineData(" ", "<dd>    Due Date: from \"12/1/2026\" to \" \"</dd>", false)]
    public void A_date_that_is_none_is_listed_and_not_set(string dueDate, string line, bool kept)
    {
        var ticket = NewTicket();

        Edit(ticket, Unchanged() with { DueDate = dueDate }, new TicketActivityUser(Me, false, true), s_none);

        ticket.TicketEvents.Single().Comment!.ShouldContain(line);
        ticket.DueDate.HasValue.ShouldBe(kept);
    }

    /// <summary>
    /// What the original's entity validation refuses on save, or its save fails on (a project that does not exist, a tag list emptied to
    /// none): invalid, and no event.
    /// </summary>
    [Theory]
    [Trait("Item", "P-013")]
    [InlineData("Title", "")]
    [InlineData("Title", " ")]
    [InlineData("Title", "501")]
    [InlineData("TicketType", "")]
    [InlineData("TicketType", "51")]
    [InlineData("Category", "")]
    [InlineData("Category", "51")]
    [InlineData("Details", null)]
    [InlineData("Priority", "26")]
    [InlineData("TagList", "101")]
    [InlineData("TagList", null)]
    [InlineData("Owner", "")]
    [InlineData("Owner", "257")]
    [InlineData("ProjectName", null)]
    public void What_the_save_refuses_is_invalid(string field, string? value)
    {
        var ticket = NewTicket();
        var text = value is not null && int.TryParse(value, CultureInfo.InvariantCulture, out var length) ? new string('x', length) : value;
        var edit = field switch
        {
            "Title" => Unchanged() with { Title = text },
            "TicketType" => Unchanged() with { TicketType = text },
            "Category" => Unchanged() with { Category = text },
            "Details" => Unchanged() with { Details = text },
            "Priority" => Unchanged() with { Priority = text },
            "TagList" => Unchanged() with { TagList = text },
            "Owner" => Unchanged() with { Owner = text },
            _ => Unchanged() with { ProjectId = 2, ProjectName = text },
        };

        Edit(ticket, edit, new TicketActivityUser(Me, false, true), s_none).ShouldBe(TicketEditOutcome.Invalid);

        ticket.TicketEvents.ShouldBeEmpty();
    }

    /// <summary>At the limits the save accepts: a title of 500, a priority of 25, a tag list of 100.</summary>
    [Fact]
    [Trait("Item", "P-013")]
    public void Values_at_their_limits_are_saved()
    {
        var ticket = NewTicket();

        Edit(ticket, Unchanged() with { Title = new string('t', 500), Priority = new string('p', 25), TagList = new string('g', 100), TicketType = new string('y', 50), Category = new string('c', 50) },
            new TicketActivityUser(Me, false, true), s_none).ShouldBe(TicketEditOutcome.Done);
    }

    /// <summary>Edit where the ticket and the role do not allow it (a closed ticket; a user who neither owns it nor is assigned it) changes nothing.</summary>
    [Theory]
    [Trait("Item", "P-013")]
    [InlineData(TicketStatus.Closed, Me)]
    [InlineData(TicketStatus.Resolved, Me)]
    [InlineData(TicketStatus.Active, "someone")]
    public void Edit_where_it_is_not_allowed_changes_nothing(TicketStatus status, string assignedTo)
    {
        var ticket = NewTicket();
        ticket.TicketStatus = status;
        ticket.AssignedTo = assignedTo;

        Edit(ticket, Changed(), new TicketActivityUser(Me, false, true), s_all).ShouldBe(TicketEditOutcome.Refused);

        (ticket.Title, ticket.TicketEvents.Count).ShouldBe(("Old title", 0));
    }

    /// <summary>A date as the form shows it: the short date of the date's own day in the culture, empty for none (<c>Ticket.DueDateAsString</c>).</summary>
    [Fact]
    [Trait("Item", "P-013")]
    public void A_date_shows_as_its_short_date()
    {
        TicketWorkflow.ShortDate(new DateTimeOffset(2026, 12, 24, 23, 30, 0, TimeSpan.FromHours(-5)), s_enUs).ShouldBe("12/24/2026");
        TicketWorkflow.ShortDate(null, s_enUs).ShouldBe(string.Empty);
    }

    private static TicketEditOutcome Edit(Ticket ticket, TicketEdit edit, TicketActivityUser user, PermissionsSetting permissions) =>
        TicketWorkflow.Edit(ticket, edit, "A note.", user, permissions, s_now, s_texts, Name, s_enUs, "modified ticket");

    private static string? Name(string? userId) => userId switch
    {
        Me => "My Name",
        Owner => "Owner Name",
        _ => null,
    };

    private static TicketEdit Unchanged() => new(
        1, "Default", "Old title", "Problem", "Software", "Low", "test,moretest", "12/1/2026", string.Empty, string.Empty, 2.50m, null, "Old details.", Owner);

    private static TicketEdit Changed() => new(
        2, "NullSoft", "New title", "Request", "Network", "High", "test,printer", "12/24/2026", "12/24/2026", "12/24/2026", 3m, 1.5m, "New details.", Me);

    private static TicketEdit Change(TicketEdit edit, string field)
    {
        var changed = Changed();
        return field switch
        {
            "Title" => edit with { Title = changed.Title },
            "Project" => edit with { ProjectId = changed.ProjectId, ProjectName = changed.ProjectName },
            "Details" => edit with { Details = changed.Details },
            "Tags" => edit with { TagList = changed.TagList },
            "Priority" => edit with { Priority = changed.Priority },
            "DueDate" => edit with { DueDate = changed.DueDate },
            "TargetDate" => edit with { TargetDate = changed.TargetDate },
            "ResolutionDate" => edit with { ResolutionDate = changed.ResolutionDate },
            "TicketType" => edit with { TicketType = changed.TicketType },
            "Category" => edit with { Category = changed.Category },
            "EstimatedDuration" => edit with { EstimatedDuration = changed.EstimatedDuration },
            "ActualDuration" => edit with { ActualDuration = changed.ActualDuration },
            _ => edit with { Owner = changed.Owner },
        };
    }

    /// <summary>A field of the ticket, or of the edit, as text in the same form.</summary>
    private static string? Value(Ticket ticket, string field) => field switch
    {
        "Title" => ticket.Title,
        "Project" => ticket.ProjectId.ToString(CultureInfo.InvariantCulture),
        "Details" => ticket.Details,
        "Tags" => ticket.TagList,
        "Priority" => ticket.Priority,
        "DueDate" => TicketWorkflow.ShortDate(ticket.DueDate, s_enUs),
        "TargetDate" => TicketWorkflow.ShortDate(ticket.TargetDate, s_enUs),
        "ResolutionDate" => TicketWorkflow.ShortDate(ticket.ResolutionDate, s_enUs),
        "TicketType" => ticket.TicketType,
        "Category" => ticket.Category,
        "EstimatedDuration" => ticket.EstimatedDuration?.ToString(CultureInfo.InvariantCulture),
        "ActualDuration" => ticket.ActualDuration?.ToString(CultureInfo.InvariantCulture),
        _ => ticket.Owner,
    };

    private static string? Value(TicketEdit edit, string field) => field switch
    {
        "Title" => edit.Title,
        "Project" => edit.ProjectId.ToString(CultureInfo.InvariantCulture),
        "Details" => edit.Details,
        "Tags" => edit.TagList,
        "Priority" => edit.Priority,
        "DueDate" => edit.DueDate,
        "TargetDate" => edit.TargetDate,
        "ResolutionDate" => edit.ResolutionDate,
        "TicketType" => edit.TicketType,
        "Category" => edit.Category,
        "EstimatedDuration" => edit.EstimatedDuration?.ToString(CultureInfo.InvariantCulture),
        "ActualDuration" => edit.ActualDuration?.ToString(CultureInfo.InvariantCulture),
        _ => edit.Owner,
    };

    private static Ticket NewTicket()
    {
        var ticket = new Ticket
        {
            TicketId = 7,
            ProjectId = 1,
            Project = new Project { ProjectId = 1, ProjectName = "Default" },
            Title = "Old title",
            TicketType = "Problem",
            Category = "Software",
            Priority = "Low",
            TagList = "test,moretest",
            Details = "Old details.",
            CreatedBy = Owner,
            Owner = Owner,
            AssignedTo = Me,
            TicketStatus = TicketStatus.Active,
            CurrentStatusSetBy = Owner,
            LastUpdateBy = Owner,
            DueDate = new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.FromHours(1)),
            EstimatedDuration = 2.50m,
        };
        ticket.TicketTags.Add(new TicketTag { TagName = "test" });
        ticket.TicketTags.Add(new TicketTag { TagName = "moretest" });
        return ticket;
    }
}
