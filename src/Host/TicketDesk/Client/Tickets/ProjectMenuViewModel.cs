using Deskizr.Contracts.Tickets;
using Microsoft.AspNetCore.Components;
using Strings = Deskizr.Contracts.Localization.Controllers.Strings;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>
/// The project menu of the signed-in bar (roadmap item P-009; the original's <c>Views/Shared/_ProjectMenu.cshtml</c> and
/// <c>NavigationController</c>): all projects, then each project by name, and the selected one named on its button; no menu with fewer
/// than two projects.
/// </summary>
public interface IProjectMenuViewModel
{
    /// <summary>The menu's entries, all projects (0) first; empty when there is no menu.</summary>
    IReadOnlyList<ProjectMenuItemDto> Items { get; }

    /// <summary>The name of the selected entry, shown on the menu's button.</summary>
    string SelectedName { get; }

    /// <summary>True when a choice failed: the page shows the error page in its place, as the original's failing request does.</summary>
    bool Failed { get; }

    /// <summary>Asks the API for the menu; on a failure there is no menu.</summary>
    Task LoadAsync(CancellationToken cancellationToken);

    /// <summary>Keeps the project chosen, then loads the page it was chosen on again, as the original redirects to the referring page.</summary>
    Task ChangeAsync(int projectId, CancellationToken cancellationToken);
}

public sealed class ProjectMenuViewModel(INavigationServiceDelegate navigationApi, NavigationManager navigation) : IProjectMenuViewModel
{
    public IReadOnlyList<ProjectMenuItemDto> Items { get; private set; } = [];

    public string SelectedName { get; private set; } = string.Empty;

    public bool Failed { get; private set; }

    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        Failed = false;
        var menu = (await navigationApi.GetProjectMenuAsync(cancellationToken)).Value;
        Items = menu is { Projects.Length: > 0 }
            ? [new ProjectMenuItemDto(0, Strings.ModelProjects_DefaultOption), .. menu.Projects]
            : [];
        SelectedName = Items.FirstOrDefault(item => item.ProjectId == menu?.SelectedProjectId)?.ProjectName ?? string.Empty;
    }

    public async Task ChangeAsync(int projectId, CancellationToken cancellationToken)
    {
        if ((await navigationApi.ChangeProjectAsync(new ChangeProject(projectId), cancellationToken)).Error is not null)
        {
            Failed = true;
            return;
        }

        navigation.NavigateTo(navigation.Uri, forceLoad: true);
    }
}
