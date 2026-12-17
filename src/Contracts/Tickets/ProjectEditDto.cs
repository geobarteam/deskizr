namespace Deskizr.Contracts.Tickets;

/// <summary>
/// A project's edit page: the project, or null when it does not exist (the original then redirects to the list); the delete offered only
/// when more than one project exists; the other projects the tickets may move to.
/// </summary>
public sealed record ProjectEditDto(ProjectDetailsDto? Project, bool EnableDelete, ProjectMenuItemDto[] ReassignList);
