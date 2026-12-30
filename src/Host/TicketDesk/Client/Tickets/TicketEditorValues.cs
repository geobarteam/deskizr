namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>What the editors hold when the form is sent: the details, the tags, and the three dates as typed or picked.</summary>
public sealed record TicketEditorValues(string? Details, string? TagList, string? DueDate, string? TargetDate, string? ResolutionDate);
