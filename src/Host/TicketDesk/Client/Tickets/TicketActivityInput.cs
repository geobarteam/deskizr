namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>What the activity form's fields hold.</summary>
public sealed class TicketActivityInput
{
    public string? AssignedTo { get; set; }

    public string? Priority { get; set; }

    /// <summary>The box of Provide Info (Reactivate Ticket) or of Re-open (Assign to me?).</summary>
    public bool Checked { get; set; }
}
