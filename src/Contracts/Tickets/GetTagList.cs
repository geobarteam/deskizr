namespace Deskizr.Contracts.Tickets;

/// <summary>
/// The tag names that start with <paramref name="Term"/> (roadmap item P-007); no term, no names, as the original's
/// <c>StartsWith(null)</c> matches none.
/// </summary>
public sealed record GetTagList(string? Term);
