namespace Deskizr.Application.Tickets.Domain;

/// <summary>What Edit's form sends, read: the project with its name (null for one that does not exist), the durations as numbers.</summary>
public sealed record TicketEdit(
    int ProjectId,
    string? ProjectName,
    string? Title,
    string? TicketType,
    string? Category,
    string? Priority,
    string? TagList,
    string? DueDate,
    string? TargetDate,
    string? ResolutionDate,
    decimal? EstimatedDuration,
    decimal? ActualDuration,
    string? Details,
    string? Owner);
