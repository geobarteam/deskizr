namespace Deskizr.Contracts.Tickets;

/// <summary>The API's own command (roadmap item P-018): a new project.</summary>
public sealed record CreateProject(string ProjectName, string? ProjectDescription);
