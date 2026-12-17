using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client.Shared.Services;
using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>The project administration's calls to the API (roadmap item P-018), answering a result in place of an exception.</summary>
public interface IProjectSettingsServiceDelegate
{
    Task<ServiceResult<ProjectListItemDto[]>> GetProjectsAsync(CancellationToken cancellationToken);

    /// <summary>The API's refusal, each message for the validation summary; none when the project was created.</summary>
    Task<IReadOnlyList<string>> CreateAsync(ProjectForm form, CancellationToken cancellationToken);

    Task<ServiceResult<ProjectEditDto>> GetProjectAsync(int projectId, CancellationToken cancellationToken);

    Task<ServiceResult<ProjectSavedDto>> UpdateAsync(int projectId, ProjectForm form, CancellationToken cancellationToken);

    Task<ServiceResult<ProjectDeletedDto>> DeleteAsync(int projectId, ReassignProject choice, CancellationToken cancellationToken);
}

public sealed class ProjectSettingsServiceDelegate(IProjectSettingsApi api) : IProjectSettingsServiceDelegate
{
    public Task<ServiceResult<ProjectListItemDto[]>> GetProjectsAsync(CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.GetProjectsAsync(cancellationToken));

    public Task<IReadOnlyList<string>> CreateAsync(ProjectForm form, CancellationToken cancellationToken) =>
        ServiceCalls.RefusalAsync(() => api.CreateAsync(form, cancellationToken));

    public Task<ServiceResult<ProjectEditDto>> GetProjectAsync(int projectId, CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.GetProjectAsync(projectId, cancellationToken));

    public Task<ServiceResult<ProjectSavedDto>> UpdateAsync(int projectId, ProjectForm form, CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.UpdateAsync(projectId, form, cancellationToken));

    public Task<ServiceResult<ProjectDeletedDto>> DeleteAsync(int projectId, ReassignProject choice, CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.DeleteAsync(projectId, choice, cancellationToken));
}

/// <summary>
/// The project list (the original's <c>ProjectSettingsController.Index</c> and <c>Views/ProjectSettings/Index.cshtml</c>): each project
/// with its tickets, a row that opens the project's edit page on a click, and the legend's more information shown and hidden. A list the
/// API cannot give shows the error page, as the original's failing action does.
/// </summary>
public interface IProjectListViewModel
{
    IReadOnlyList<ProjectListItemDto> Projects { get; }

    bool ShowMoreInfo { get; }

    Task LoadAsync();

    void ToggleMoreInfo();

    /// <summary>The project's edit page, as the row's link (the original's <c>clickable</c> row script).</summary>
    void Open(int projectId);
}

public sealed class ProjectListViewModel(IProjectSettingsServiceDelegate projects, NavigationManager navigation) : IProjectListViewModel
{
    public IReadOnlyList<ProjectListItemDto> Projects { get; private set; } = [];

    public bool ShowMoreInfo { get; private set; }

    public async Task LoadAsync() => Projects = ProjectPages.Done(await projects.GetProjectsAsync(CancellationToken.None));

    public void ToggleMoreInfo() => ShowMoreInfo = !ShowMoreInfo;

    public void Open(int projectId) => navigation.NavigateTo(ProjectPages.Edit(projectId));
}

/// <summary>
/// The new project page (the original's <c>ProjectSettingsController.New</c> and <c>Views/ProjectSettings/New.cshtml</c>): the form, the
/// API's refusal in the validation summary, the list after the project was created.
/// </summary>
public interface INewProjectViewModel
{
    ProjectForm Model { get; }

    IReadOnlyList<string> Errors { get; }

    /// <summary>A post the form's own rules refused: the API's earlier messages go.</summary>
    void Refused();

    Task SubmitAsync();
}

public sealed class NewProjectViewModel(IProjectSettingsServiceDelegate projects, NavigationManager navigation) : INewProjectViewModel
{
    public ProjectForm Model { get; } = new();

    public IReadOnlyList<string> Errors { get; private set; } = [];

    public void Refused() => Errors = [];

    public async Task SubmitAsync()
    {
        Errors = await projects.CreateAsync(Model with { }, CancellationToken.None);
        if (Errors.Count == 0)
        {
            navigation.NavigateTo(ProjectPages.List);
        }
    }
}

/// <summary>
/// A project's edit page (the original's <c>ProjectSettingsController.Edit</c> and <c>Delete</c>, <c>Views/ProjectSettings/Edit.cshtml</c>):
/// the list for a project that does not exist; a save that changed something goes to the list, one that changed nothing stays; the delete
/// dialog, offered while another project exists, asks for the project the tickets move to, and goes to the list after the delete or shows
/// the page again, read anew, when the original refuses it. A delete the API cannot do shows the error page.
/// </summary>
public interface IEditProjectViewModel
{
    ProjectForm Model { get; }

    ReassignProject Choice { get; }

    IReadOnlyList<string> Errors { get; }

    bool EnableDelete { get; }

    IReadOnlyList<ProjectMenuItemDto> ReassignList { get; }

    bool DeleteDialogOpen { get; }

    Task LoadAsync(int projectId);

    void Refused();

    Task SubmitAsync();

    void OpenDeleteDialog();

    void CloseDeleteDialog();

    Task DeleteAsync();
}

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

/// <summary>The addresses of the project administration's pages, and the one failure handling of its reads.</summary>
public static class ProjectPages
{
    public const string List = "/admin/projects";

    public static string Edit(int projectId) => $"/admin/project/{projectId}";

    /// <summary>The value, or the error page when the API failed.</summary>
    public static T Done<T>(ServiceResult<T> result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return result.Error is { } error ? throw new InvalidOperationException(error) : result.Value!;
    }
}
