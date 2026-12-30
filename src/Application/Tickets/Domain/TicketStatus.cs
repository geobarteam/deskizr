namespace Deskizr.Application.Tickets.Domain;

/// <summary>A ticket's status, stored as its number (the original's <c>TicketDesk.Domain/Model/TicketStatus.cs</c>).</summary>
public enum TicketStatus
{
    Active = 0,
    MoreInfo = 1,
    Resolved = 2,
    Closed = 3,
}
