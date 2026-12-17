namespace Deskizr.Application.Tickets.Domain;

/// <summary>What the new ticket form posts, read (roadmap item P-011): the dates and the durations as values, an empty choice as it came.</summary>
public sealed record NewTicketValues(
    int ProjectId,
    string Title,
    string TicketType,
    string Category,
    string? Priority,
    bool AffectsCustomer,
    DateTimeOffset? DueDate,
    DateTimeOffset? TargetDate,
    DateTimeOffset? ResolutionDate,
    decimal? EstimatedDuration,
    decimal? ActualDuration,
    string? TagList,
    string Details,
    bool IsHtml,
    string? Owner,
    string? AssignedTo);
