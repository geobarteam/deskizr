namespace Deskizr.Contracts.Tickets;

/// <summary>The API's own query (roadmap item P-009): the project menu of the signed-in user.</summary>
public sealed record GetProjectMenu(string UserId);
