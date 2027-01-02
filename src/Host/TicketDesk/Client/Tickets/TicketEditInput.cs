namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>What Edit's fields hold (roadmap item P-013): the project, the title, the lists, the tags in their order, the dates and the durations as texts, and the owner.</summary>
public sealed class TicketEditInput
{
    public int ProjectId { get; set; }

    public string? Title { get; set; }

    public string? TicketType { get; set; }

    public string? Category { get; set; }

    public string? Priority { get; set; }

    public IReadOnlyList<string> Tags { get; set; } = [];

    public string DueDate { get; set; } = string.Empty;

    public string TargetDate { get; set; } = string.Empty;

    public string ResolutionDate { get; set; } = string.Empty;

    public string? EstimatedDuration { get; set; }

    public string? ActualDuration { get; set; }

    public string? Owner { get; set; }
}
