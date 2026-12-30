namespace Deskizr.Application.Tickets.Domain;

/// <summary>A tag of a ticket (<c>dbo.TicketTags</c>, <c>TicketDesk.Domain/Model/TicketTag.cs</c>).</summary>
public sealed class TicketTag
{
    public int TicketTagId { get; set; }

    public required string TagName { get; set; }

    public int TicketId { get; set; }
}
