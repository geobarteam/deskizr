using Deskizr.Contracts.Tickets;
using Microsoft.AspNetCore.Components;
using Strings = Deskizr.Contracts.Localization.Controllers.Strings;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

public sealed class ProjectMenuViewModel(INavigationServiceDelegate navigationApi, NavigationManager navigation) : IProjectMenuViewModel
{
    public IReadOnlyList<ProjectMenuItemDto> Items { get; private set; } = [];

    public string SelectedName { get; private set; } = string.Empty;

    public bool Failed { get; private set; }

    public event Action? Changed;

    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        Failed = false;
        var menu = (await navigationApi.GetProjectMenuAsync(cancellationToken)).Value;
        Items = menu is { Projects.Length: > 0 }
            ? [new ProjectMenuItemDto(0, Strings.ModelProjects_DefaultOption), .. menu.Projects]
            : [];
        SelectedName = Items.FirstOrDefault(item => item.ProjectId == menu?.SelectedProjectId)?.ProjectName ?? string.Empty;
        Changed?.Invoke();
    }

    public async Task ChangeAsync(int projectId, CancellationToken cancellationToken)
    {
        if ((await navigationApi.ChangeProjectAsync(new ChangeProject(projectId), cancellationToken)).Error is not null)
        {
            Failed = true;
            Changed?.Invoke();
            return;
        }

        navigation.NavigateTo(navigation.Uri, forceLoad: true);
    }
}
