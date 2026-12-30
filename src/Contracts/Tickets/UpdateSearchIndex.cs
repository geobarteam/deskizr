namespace Deskizr.Contracts.Tickets;

/// <summary>
/// The API's own command (roadmap item P-016): the tickets of the numbers into the search index after their save, or, with none, the
/// index rebuilt from every ticket (DEV-12, at start).
/// </summary>
public sealed record UpdateSearchIndex(int[]? TicketIds);
