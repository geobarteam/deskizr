namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>What Edit's bound fields hold (roadmap item P-013): the project, the title, the lists, the durations as typed and the owner.</summary>
public sealed class TicketEditInput
{
    public int ProjectId { get; set; }

    public string? Title { get; set; }

    public string? TicketType { get; set; }

    public string? Category { get; set; }

    public string? Priority { get; set; }

    public string? EstimatedDuration { get; set; }

    public string? ActualDuration { get; set; }

    public string? Owner { get; set; }
}
