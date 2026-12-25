namespace Deskizr.Application.Tickets.Domain;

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
