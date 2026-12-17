namespace Deskizr.Application.Tickets.Domain;

/// <summary>What an activity's form sends: the comment, the user and the priority chosen, whether the ticket is reactivated.</summary>
public sealed record TicketActivityChange(string? Comment, string? AssignedTo, string? Priority, bool Reactivate);
