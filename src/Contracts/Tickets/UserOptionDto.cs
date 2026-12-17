namespace Deskizr.Contracts.Tickets;

/// <summary>A user a filter offers: the user's id, the value the filter posts, and the user's display name.</summary>
public sealed record UserOptionDto(string Id, string DisplayName);
