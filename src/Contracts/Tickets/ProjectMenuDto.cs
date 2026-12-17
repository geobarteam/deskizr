namespace Deskizr.Contracts.Tickets;

/// <summary>
/// The project menu (the original's <c>NavigationController.ProjectMenu</c>): the projects by name, none when there are fewer than two
/// (no menu), and the user's selected project, 0 for all projects or for a selected project that no longer exists.
/// </summary>
public sealed record ProjectMenuDto(int SelectedProjectId, ProjectMenuItemDto[] Projects);
