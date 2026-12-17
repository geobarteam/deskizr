namespace Deskizr.Application.Tickets.Domain;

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
