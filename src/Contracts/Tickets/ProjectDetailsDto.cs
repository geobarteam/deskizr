namespace Deskizr.Contracts.Tickets;

/// <summary>A project's name and description, as its edit page shows them.</summary>
public sealed record ProjectDetailsDto(int ProjectId, string ProjectName, string? ProjectDescription);
