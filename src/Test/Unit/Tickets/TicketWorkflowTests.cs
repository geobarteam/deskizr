using Deskizr.Application.Tickets.Domain;
using Shouldly;

namespace Deskizr.Test.Unit.Tickets;

/// <summary>
/// P-012: what each activity does to a ticket (the original's <c>TicketDesk.Domain/TicketActionManager.cs</c>) and what the save adds to it
/// (<c>TdDomainContext.PrePopulateModifiedTicket</c>, <c>Ticket.EnsureSubscribers</c>): the status, the assignee, the priority, the event
/// with its description, who updated the ticket and set its status, and the subscribers. An activity the ticket and the role do not allow
/// changes nothing (<c>CheckSecurity</c>).
/// </summary>
public sealed class TicketWorkflowTests
{
    private const string Me = "me";
    private const string Other = "other";
    private const string Owner = "owner";

    private static readonly DateTimeOffset s_then = new(2026, 12, 1, 8, 0, 0, TimeSpan.FromHours(1));
    private static readonly DateTimeOffset s_now = new(2026, 12, 12, 10, 30, 0, TimeSpan.FromHours(1));

    public static TheoryData<TicketActivity, TicketStatus, string, string?, string?, bool, TicketStatus, string?> Changes => new()
    {
        // activity, status, owner, assigned, assign to, reactivate, status after, assigned after
        { TicketActivity.AddComment, TicketStatus.Active, Owner, Other, null, false, TicketStatus.Active, Other },
        { TicketActivity.SupplyMoreInfo, TicketStatus.MoreInfo, Owner, Other, null, true, TicketStatus.Active, Other },
        { TicketActivity.SupplyMoreInfo, TicketStatus.MoreInfo, Owner, Other, null, false, TicketStatus.MoreInfo, Other },
        { TicketActivity.CancelMoreInfo, TicketStatus.MoreInfo, Owner, Me, null, false, TicketStatus.Active, Me },
        { TicketActivity.RequestMoreInfo, TicketStatus.Active, Owner, Me, null, false, TicketStatus.MoreInfo, Me },
        { TicketActivity.TakeOver, TicketStatus.Active, Owner, Other, null, false, TicketStatus.Active, Me },
        { TicketActivity.Resolve, TicketStatus.Active, Owner, Me, null, false, TicketStatus.Resolved, Me },
        { TicketActivity.Assign, TicketStatus.Active, Owner, null, Other, false, TicketStatus.Active, Other },
        { TicketActivity.ReAssign, TicketStatus.Active, Owner, Owner, Other, false, TicketStatus.Active, Other },
        { TicketActivity.Pass, TicketStatus.Active, Owner, Me, Other, false, TicketStatus.Active, Other },
        { TicketActivity.Close, TicketStatus.Resolved, Me, Other, null, false, TicketStatus.Closed, Other },
        { TicketActivity.ReOpen, TicketStatus.Closed, Owner, Me, null, false, TicketStatus.Active, null },
        { TicketActivity.GiveUp, TicketStatus.Active, Owner, Me, null, false, TicketStatus.Active, null },
        { TicketActivity.ForceClose, TicketStatus.Active, Me, null, null, false, TicketStatus.Closed, null },
    };

    [Theory]
    [Trait("Item", "P-012")]
    [MemberData(nameof(Changes))]
    public void Each_activity_sets_the_status_and_the_assignee(
        TicketActivity activity, TicketStatus status, string owner, string? assignedTo, string? assignTo, bool reactivate, TicketStatus statusAfter, string? assignedAfter)
    {
        var ticket = NewTicket(status, owner, assignedTo);

        var done = Perform(ticket, activity, new TicketActivityChange("A comment", assignTo, null, reactivate));

        done.ShouldBeTrue();
        (ticket.TicketStatus, ticket.AssignedTo).ShouldBe((statusAfter, assignedAfter));
        ticket.TicketEvents.Single().ForActivity.ShouldBe(activity);
    }

    [Fact]
    [Trait("Item", "P-012")]
    public void The_event_records_the_user_the_time_the_comment_and_the_description()
    {
        var ticket = NewTicket(TicketStatus.Active, Owner, Other);

        Perform(ticket, TicketActivity.AddComment, new TicketActivityChange("Looked at it.", null, null, false));

        var written = ticket.TicketEvents.Single();
        (written.EventBy, written.EventDate, written.Comment, written.IsHtml, written.EventDescription).ShouldBe((Me, s_now, "Looked at it.", false, "AddComment||"));
        (ticket.LastUpdateBy, ticket.LastUpdateDate).ShouldBe((Me, s_now));
        (ticket.CurrentStatusSetBy, ticket.CurrentStatusDate).ShouldBe((Owner, s_then));
    }

    [Fact]
    [Trait("Item", "P-012")]
    public void A_change_of_status_records_who_set_it_and_when()
    {
        var ticket = NewTicket(TicketStatus.Active, Owner, Me);

        Perform(ticket, TicketActivity.Resolve, new TicketActivityChange("Done.", null, null, false));

        (ticket.CurrentStatusSetBy, ticket.CurrentStatusDate).ShouldBe((Me, s_now));
    }

    /// <summary>A priority chosen is set and named in the event when it changes, and is neither when it is the same or none.</summary>
    [Theory]
    [Trait("Item", "P-012")]
    [InlineData("High", "High", "Assign|High|other")]
    [InlineData("Low", "Low", "Assign||other")]
    [InlineData("", "Low", "Assign||other")]
    [InlineData(null, "Low", "Assign||other")]
    public void A_changed_priority_is_set_and_described(string? priority, string priorityAfter, string description)
    {
        var ticket = NewTicket(TicketStatus.Active, Owner, null);

        Perform(ticket, TicketActivity.Assign, new TicketActivityChange(null, Other, priority, false));

        ticket.Priority.ShouldBe(priorityAfter);
        ticket.TicketEvents.Single().EventDescription.ShouldBe(description);
    }

    /// <summary>Assign, Re-assign or Pass to oneself is Take Over, with the priority chosen (<c>ChangeAssignment</c>).</summary>
    [Theory]
    [Trait("Item", "P-012")]
    [InlineData(TicketActivity.Assign, null)]
    [InlineData(TicketActivity.ReAssign, Other)]
    public void Assigning_oneself_takes_the_ticket_over(TicketActivity activity, string? assignedTo)
    {
        var ticket = NewTicket(TicketStatus.Active, Owner, assignedTo);

        Perform(ticket, activity, new TicketActivityChange(null, Me, "High", false));

        ticket.AssignedTo.ShouldBe(Me);
        var written = ticket.TicketEvents.Single();
        (written.ForActivity, written.EventDescription).ShouldBe((TicketActivity.TakeOver, "TakeOver|High|"));
    }

    [Fact]
    [Trait("Item", "P-012")]
    public void Take_over_keeps_the_same_priority_out_of_the_event()
    {
        var ticket = NewTicket(TicketStatus.Active, Owner, null);

        Perform(ticket, TicketActivity.TakeOver, new TicketActivityChange(null, null, "Low", false));

        ticket.TicketEvents.Single().EventDescription.ShouldBe("TakeOver||");
    }

    /// <summary>The owner, the new assignee and the one before are subscribed, each once (<c>Ticket.EnsureSubscribers</c>).</summary>
    [Fact]
    [Trait("Item", "P-012")]
    public void The_owner_and_the_assignees_old_and_new_are_subscribed()
    {
        var ticket = NewTicket(TicketStatus.Active, Owner, Me);
        ticket.TicketSubscribers.Add(new TicketSubscriber { TicketId = 7, SubscriberId = Owner });

        Perform(ticket, TicketActivity.Pass, new TicketActivityChange(null, Other, null, false));

        ticket.TicketSubscribers.Select(subscriber => subscriber.SubscriberId).ShouldBe([Owner, Other, Me]);
    }

    [Theory]
    [Trait("Item", "P-012")]
    [InlineData(TicketActivity.Resolve, false)]
    [InlineData(TicketActivity.TakeOver, false)]
    [InlineData(TicketActivity.Assign, false)]
    [InlineData(TicketActivity.Close, true)]
    public void An_activity_the_ticket_or_the_role_does_not_allow_changes_nothing(TicketActivity activity, bool helpDesk)
    {
        var ticket = NewTicket(TicketStatus.Active, Owner, Other);

        var done = TicketWorkflow.Perform(ticket, activity, new TicketActivityChange("x", Me, "High", true), new TicketActivityUser(Me, false, helpDesk), s_now, Describe);

        done.ShouldBeFalse();
        (ticket.TicketStatus, ticket.AssignedTo, ticket.Priority, ticket.LastUpdateBy).ShouldBe((TicketStatus.Active, Other, "Low", Owner));
        ticket.TicketEvents.ShouldBeEmpty();
        ticket.TicketSubscribers.ShouldBeEmpty();
    }

    /// <summary>
    /// P-014: the event notifies every subscriber once, a watcher and those the activity subscribed: new and unread, and read for the user
    /// who wrote it (<c>TicketEvent.CreateSubscriberEventNotifications</c>).
    /// </summary>
    [Fact]
    [Trait("Item", "P-014")]
    public void The_event_notifies_every_subscriber_and_is_read_for_its_writer()
    {
        var ticket = NewTicket(TicketStatus.Active, Owner, Me);
        ticket.TicketSubscribers.Add(new TicketSubscriber { TicketId = 7, SubscriberId = Other });

        Perform(ticket, TicketActivity.AddComment, new TicketActivityChange("Seen.", null, null, false));

        ticket.TicketEvents.Single().TicketEventNotifications.Select(n => (n.SubscriberId, n.IsNew, n.IsRead))
            .ShouldBe([(Other, true, false), (Owner, true, false), (Me, false, true)]);
    }

    /// <summary>The activities whose comment the form requires (<c>CommentRequired</c> on <c>TicketActivity</c>).</summary>
    [Fact]
    [Trait("Item", "P-012")]
    public void The_comment_is_required_for_the_activities_that_say_so()
    {
        TicketWorkflow.Activities.Where(TicketWorkflow.IsCommentRequired).ShouldBe(
            [TicketActivity.AddComment, TicketActivity.SupplyMoreInfo, TicketActivity.RequestMoreInfo, TicketActivity.Resolve, TicketActivity.ReOpen, TicketActivity.GiveUp, TicketActivity.ForceClose]);
        TicketWorkflow.Activities.Count.ShouldBe(14); // 13 of P-012 and Edit Attachments of P-015 (DEV-32)
    }

    private static Ticket NewTicket(TicketStatus status, string owner, string? assignedTo) => new()
    {
        TicketId = 7,
        TicketType = "Problem",
        Category = "Software",
        Title = "A ticket",
        Details = "Details",
        CreatedBy = owner,
        Owner = owner,
        AssignedTo = assignedTo,
        Priority = "Low",
        TicketStatus = status,
        CurrentStatusSetBy = owner,
        CurrentStatusDate = s_then,
        LastUpdateBy = owner,
        LastUpdateDate = s_then,
    };

    private static bool Perform(Ticket ticket, TicketActivity activity, TicketActivityChange change) =>
        TicketWorkflow.Perform(ticket, activity, change, new TicketActivityUser(Me, IsAdministrator: false, IsHelpDeskUser: true), s_now, Describe);

    /// <summary>The description as the handler's resources would make it, kept as its three parts so a test reads what it was given.</summary>
    private static string Describe(TicketActivity activity, string? newPriority, string? assignedTo) => $"{activity}|{newPriority}|{assignedTo}";
}
