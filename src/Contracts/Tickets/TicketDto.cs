namespace Deskizr.Contracts.Tickets;

/// <summary>
/// A ticket's page (the original's <c>Views/Ticket/Index.cshtml</c> with <c>_TicketDetails</c>, <c>_TicketEvents</c>, <c>_TicketFiles</c>
/// and the activity buttons): the users by their display names (null for no or an unknown user), the status by its name and its display
/// name, the dates as stored, the details and each comment as sanitized HTML, the events newest first, the files by name.
/// </summary>
public sealed record TicketDto(
    int TicketId,
    string Title,
    string TicketStatus,
    string TicketStatusName,
    string? ProjectName,
    string[] Tags,
    string? Priority,
    string Category,
    string TicketType,
    string? AssignedToName,
    string? OwnerName,
    string? LastUpdateByName,
    DateTimeOffset LastUpdateDate,
    string? CurrentStatusSetByName,
    DateTimeOffset CurrentStatusDate,
    string? CreatedByName,
    DateTimeOffset CreatedDate,
    DateTimeOffset? DueDate,
    DateTimeOffset? TargetDate,
    DateTimeOffset? ResolutionDate,
    decimal? EstimatedDuration,
    decimal? ActualDuration,
    string DetailsHtml,
    string[] Subscribers,
    bool IsSubscribed,
    TicketActivityDto[] Activities,
    TicketEventDto[] Events,
    string[] Files);
