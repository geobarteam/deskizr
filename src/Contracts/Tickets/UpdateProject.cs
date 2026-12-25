namespace Deskizr.Contracts.Tickets;

/// <summary>The API's own command (roadmap item P-018): a project's name and description changed.</summary>
public sealed record UpdateProject(int ProjectId, string ProjectName, string? ProjectDescription);
