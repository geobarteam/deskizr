namespace Deskizr.Contracts.Tickets;

/// <summary>
/// The search page: the line that names the projects searched, shown when a term was searched and more than one project exists, and
/// the tickets found, best match first.
/// </summary>
public sealed record SearchResultsDto(string? ProjectLine, SearchResultDto[] Tickets);
