using Deskizr.Contracts.Tickets;
using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

public sealed class ProjectListViewModel(IProjectSettingsServiceDelegate projects, NavigationManager navigation) : IProjectListViewModel
{
    public IReadOnlyList<ProjectListItemDto> Projects { get; private set; } = [];

    public bool ShowMoreInfo { get; private set; }

    public async Task LoadAsync() => Projects = ProjectPages.Done(await projects.GetProjectsAsync(CancellationToken.None));

    public void ToggleMoreInfo() => ShowMoreInfo = !ShowMoreInfo;

    public void Open(int projectId) => navigation.NavigateTo(ProjectPages.Edit(projectId));
}
