namespace Deskizr.Contracts.Tickets;

/// <summary>
/// Edit's fields (roadmap item P-013; the original's <c>Views/TicketActivity/_EditTicketInfo.cshtml</c>): the projects by name when there are
/// more than one, the ticket's values as the form shows them (the dates as short dates and the durations as numbers in the request's culture),
/// the settings' lists, and what the user's role and the permissions allow: the priority list (null when not), the tags (null when not), the
/// owners, every ticket user by display name (null when not). The details are edited in the ticket's own editor (summernote when HTML).
/// </summary>
public sealed record TicketEditFormDto(
    bool IsMultiProject,
    ProjectMenuItemDto[] Projects,
    int ProjectId,
    string Title,
    string[] TicketTypes,
    string TicketType,
    string[] Categories,
    string Category,
    string[]? Priorities,
    string? Priority,
    string[]? Tags,
    string DueDate,
    string TargetDate,
    string ResolutionDate,
    string EstimatedDuration,
    string ActualDuration,
    bool IsHtml,
    string Details,
    UserOptionDto[]? Owners,
    string Owner);
