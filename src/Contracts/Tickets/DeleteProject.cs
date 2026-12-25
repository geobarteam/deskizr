namespace Deskizr.Contracts.Tickets;

/// <summary>The API's own command (roadmap item P-018): a project removed by the user, its tickets moved to another.</summary>
public sealed record DeleteProject(int ProjectId, int ReassignTo, string UserId);
