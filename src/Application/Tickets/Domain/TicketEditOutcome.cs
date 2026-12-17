namespace Deskizr.Application.Tickets.Domain;

/// <summary>What Edit did: done, refused where the ticket and the role do not allow it, or invalid where the original's save fails.</summary>
public enum TicketEditOutcome
{
    Done,
    Refused,
    Invalid,
}
