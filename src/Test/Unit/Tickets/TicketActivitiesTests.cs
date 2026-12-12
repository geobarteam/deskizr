using Deskizr.Application.Tickets.Domain;
using Shouldly;

namespace Deskizr.Test.Unit.Tickets;

/// <summary>
/// P-010: the activities a user may use on a ticket (the original's <c>Ticket.GetAvailableActivites</c>, <c>Ticket.cs:311-393</c>, within
/// <c>TdDomainSecurityProviderBase.GetValidTicketActivities</c>, <c>TdDomainSecurityProviderBase.cs:63-114</c>): what the ticket's state
/// allows the user, kept to what the role permits, in the order of the flags; an administrator also gets what the owner may do.
/// </summary>
public sealed class TicketActivitiesTests
{
    private const string Me = "me";
    private const string Other = "other";
    private const string Owner = "owner";

    public static TheoryData<string, TicketStatus, string, string?, string, string> Cases => new()
    {
        // case, status, owner, assigned, role, expected
        { "internal, owner, open, unassigned", TicketStatus.Active, Me, null, "internal", "AddComment, ForceClose, ModifyAttachments, EditTicketInfo" },
        { "internal, not the owner, open, assigned to another", TicketStatus.Active, Other, Other, "internal", "AddComment, ModifyAttachments" },
        { "internal, owner, more info", TicketStatus.MoreInfo, Me, Other, "internal", "SupplyMoreInfo, ForceClose, ModifyAttachments, EditTicketInfo" },
        { "internal, owner, resolved", TicketStatus.Resolved, Me, Other, "internal", "Close, ReOpen" },
        { "internal, closed", TicketStatus.Closed, Other, Other, "internal", "ReOpen" },
        { "help desk, open, unassigned", TicketStatus.Active, Other, null, "helpdesk", "AddComment, TakeOver, Assign, ModifyAttachments" },
        { "help desk, open, assigned to another", TicketStatus.Active, Other, Other, "helpdesk", "AddComment, TakeOver, ReAssign, ModifyAttachments" },
        { "help desk, open, assigned to me", TicketStatus.Active, Other, Me, "helpdesk", "AddComment, RequestMoreInfo, Resolve, Pass, GiveUp, ForceClose, ModifyAttachments, EditTicketInfo" },
        { "help desk, more info, assigned to me", TicketStatus.MoreInfo, Other, Me, "helpdesk", "SupplyMoreInfo, CancelMoreInfo, Pass, GiveUp, ForceClose, ModifyAttachments, EditTicketInfo" },
        { "help desk, more info, assigned to another", TicketStatus.MoreInfo, Other, Other, "helpdesk", "SupplyMoreInfo, TakeOver, ReAssign, ModifyAttachments" },
        { "help desk, resolved, assigned to me", TicketStatus.Resolved, Other, Me, "helpdesk", "Pass, ReOpen, GiveUp, ForceClose" },
        { "help desk, resolved, owner and assigned", TicketStatus.Resolved, Me, Me, "helpdesk", "Pass, Close, ReOpen, GiveUp" },
        { "help desk, resolved, another's", TicketStatus.Resolved, Other, Other, "helpdesk", "TakeOver, ReAssign, ReOpen" },
        { "administrator, as the owner too", TicketStatus.Active, Owner, null, "admin", "AddComment, TakeOver, Assign, ForceClose, ModifyAttachments, EditTicketInfo" },
        { "administrator, resolved, the owner closes", TicketStatus.Resolved, Owner, Other, "admin", "TakeOver, ReAssign, Close, ReOpen" },
        { "no ticket role", TicketStatus.Active, Me, null, "none", "" },
    };

    [Theory]
    [Trait("Item", "P-010")]
    [MemberData(nameof(Cases))]
    public void The_activities_are_what_the_ticket_allows_the_user_within_the_role(
        string scenario, TicketStatus status, string owner, string? assignedTo, string role, string expected)
    {
        var ticket = new Ticket
        {
            TicketId = 7,
            TicketType = "Problem",
            Category = "Software",
            Title = scenario,
            Details = "Details",
            CreatedBy = owner,
            Owner = owner,
            AssignedTo = assignedTo,
            TicketStatus = status,
            CurrentStatusSetBy = owner,
            LastUpdateBy = owner,
        };

        var activities = TicketActivities.ValidFor(ticket, Me, isAdministrator: role == "admin", isHelpDeskUser: role == "helpdesk", isInternalUser: role == "internal");

        string.Join(", ", activities).ShouldBe(expected);
    }
}
