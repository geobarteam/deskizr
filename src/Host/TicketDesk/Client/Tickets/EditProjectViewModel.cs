using Deskizr.Contracts.Tickets;
using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

public sealed class EditProjectViewModel(IProjectSettingsServiceDelegate projects, NavigationManager navigation) : IEditProjectViewModel
{
    private int _projectId;

    public ProjectForm Model { get; private set; } = new();

    public ReassignProject Choice { get; private set; } = new();

    public IReadOnlyList<string> Errors { get; private set; } = [];

    public bool EnableDelete { get; private set; }

    public IReadOnlyList<ProjectMenuItemDto> ReassignList { get; private set; } = [];

    public bool DeleteDialogOpen { get; private set; }

    public async Task LoadAsync(int projectId)
    {
        this._projectId = projectId;
        var edit = ProjectPages.Done(await projects.GetProjectAsync(projectId, CancellationToken.None));
        if (edit.Project is not { } project)
        {
            navigation.NavigateTo(ProjectPages.List);
            return;
        }

        Model = new ProjectForm { ProjectName = project.ProjectName, ProjectDescription = project.ProjectDescription };
        Choice = new ReassignProject();
        Errors = [];
        EnableDelete = edit.EnableDelete;
        ReassignList = edit.ReassignList;
        DeleteDialogOpen = false;
    }

    public void Refused() => Errors = [];

    public async Task SubmitAsync()
    {
        var result = await projects.UpdateAsync(_projectId, Model with { }, CancellationToken.None);
        Errors = result.Error is { } error ? [error] : [];
        if (result.Value is { Saved: true })
        {
            navigation.NavigateTo(ProjectPages.List);
        }
    }

    public void OpenDeleteDialog() => DeleteDialogOpen = true;

    public void CloseDeleteDialog() => DeleteDialogOpen = false;

    public async Task DeleteAsync()
    {
        var deleted = ProjectPages.Done(await projects.DeleteAsync(_projectId, Choice with { }, CancellationToken.None));
        if (deleted.BackToList)
        {
            navigation.NavigateTo(ProjectPages.List);
            return;
        }

        await LoadAsync(_projectId);
    }
}
