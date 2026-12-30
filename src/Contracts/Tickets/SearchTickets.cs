namespace Deskizr.Contracts.Tickets;

/// <summary>The API's own query: the signed-in user's search for <paramref name="Term"/> in the selected project (roadmap item P-016).</summary>
public sealed record SearchTickets(string UserId, string? Term);
