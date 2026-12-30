namespace Deskizr.Contracts.Tickets;

/// <summary>
/// Edit's post (the original's <c>TicketActivityController.EditTicketInfo</c> parameters): each value as the form sends it, null for a field
/// the form does not show; the durations as typed, read in the server's culture as the original's binding reads them.
/// </summary>
public sealed record TicketEditValues(
    int ProjectId,
    string? Title,
    string? TicketType,
    string? Category,
    string? Priority,
    string? TagList,
    string? DueDate,
    string? TargetDate,
    string? ResolutionDate,
    string? EstimatedDuration,
    string? ActualDuration,
    string? Details,
    string? Owner);
