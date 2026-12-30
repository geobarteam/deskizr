namespace Deskizr.Application.Tickets.Domain;

/// <summary>The words of Edit's list of changes: its title, the line of a change from one value to another, and each field's name.</summary>
public sealed record TicketEditTexts(
    string Changes,
    string FromTo,
    string Title,
    string Project,
    string Details,
    string Tags,
    string Priority,
    string DueDate,
    string TargetDate,
    string ResolutionDate,
    string TicketType,
    string Category,
    string EstimatedDuration,
    string ActualDuration,
    string Owner);
