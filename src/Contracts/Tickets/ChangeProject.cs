namespace Deskizr.Contracts.Tickets;

/// <summary>A choice in the project menu (the original's <c>/navigation/change-project/{projectId}</c>): a project, or 0 for all projects.</summary>
public sealed record ChangeProject(int ProjectId);
