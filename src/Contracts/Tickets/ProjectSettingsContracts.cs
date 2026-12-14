using System.ComponentModel.DataAnnotations;
using Deskizr.Contracts.Localization;
using Refit;
using DomainStrings = Deskizr.Contracts.Localization.Domain.Strings;
using EditTexts = Deskizr.Contracts.Localization.Views.ProjectSettings.Edit;

namespace Deskizr.Contracts.Tickets;

/// <summary>A project of the project list (the original's <c>ProjectListViewModelItem</c>): its name, its description and its number of tickets.</summary>
public sealed record ProjectListItemDto(int ProjectId, string ProjectName, string? ProjectDescription, int NumberOfTickets);

/// <summary>
/// The new and the edit project form (the original's <c>Project</c> model, <c>TicketDesk.Domain/Model/Project.cs</c>): the same fields,
/// labels and messages, from the same resources, on the client's form and on the API.
/// </summary>
public sealed record ProjectForm
{
    [Required(ErrorMessageResourceName = nameof(Validation.FieldRequired), ErrorMessageResourceType = typeof(Validation))]
    [StringLength(100, ErrorMessageResourceName = nameof(Validation.FieldMaximumLength), ErrorMessageResourceType = typeof(Validation))]
    [Display(Name = nameof(DomainStrings.Project_Name), ResourceType = typeof(DomainStrings))]
    public string? ProjectName { get; set; }

    [StringLength(500, ErrorMessageResourceName = nameof(Validation.FieldMaximumLength), ErrorMessageResourceType = typeof(Validation))]
    [Display(Name = nameof(DomainStrings.Project_Description), ResourceType = typeof(DomainStrings))]
    public string? ProjectDescription { get; set; }
}

/// <summary>A project's name and description, as its edit page shows them.</summary>
public sealed record ProjectDetailsDto(int ProjectId, string ProjectName, string? ProjectDescription);

/// <summary>
/// A project's edit page: the project, or null when it does not exist (the original then redirects to the list); the delete offered only
/// when more than one project exists; the other projects the tickets may move to.
/// </summary>
public sealed record ProjectEditDto(ProjectDetailsDto? Project, bool EnableDelete, ProjectMenuItemDto[] ReassignList);

/// <summary>An edit's outcome: false when nothing changed, and the original then shows the edit page again.</summary>
public sealed record ProjectSavedDto(bool Saved);

/// <summary>The delete dialog's choice: the project the tickets move to, required.</summary>
public sealed record ReassignProject
{
    [Required(ErrorMessageResourceName = nameof(EditTexts.ProjectRequired), ErrorMessageResourceType = typeof(EditTexts))]
    public int? ReassignTo { get; set; }
}

/// <summary>
/// A delete's outcome: back to the list when the project was removed or did not exist; otherwise (one project only, or no project to
/// move the tickets to) the original shows the project's edit page again.
/// </summary>
public sealed record ProjectDeletedDto(bool BackToList);

/// <summary>The API's own query (roadmap item P-018): every project with its number of tickets.</summary>
public sealed record GetProjects;

/// <summary>The API's own query (roadmap item P-018): one project's edit page.</summary>
public sealed record GetProjectEdit(int ProjectId);

/// <summary>The API's own command (roadmap item P-018): a new project.</summary>
public sealed record CreateProject(string ProjectName, string? ProjectDescription);

/// <summary>The API's own command (roadmap item P-018): a project's name and description changed.</summary>
public sealed record UpdateProject(int ProjectId, string ProjectName, string? ProjectDescription);

/// <summary>The API's own command (roadmap item P-018): a project removed, its tickets moved to another.</summary>
public sealed record DeleteProject(int ProjectId, int ReassignTo);

/// <summary>
/// The project administration's API for administrators (roadmap item P-018; the original's <c>ProjectSettingsController</c>), its form
/// posts JSON requests (DEV-7): the route equals the controller's.
/// </summary>
public interface IProjectSettingsApi
{
    /// <summary>Every project, by id, with its number of tickets.</summary>
    [Get("/api/admin/projects")]
    Task<ProjectListItemDto[]> GetProjectsAsync(CancellationToken cancellationToken);

    /// <summary>A new project; 204, 400 with the form's messages.</summary>
    [Post("/api/admin/projects")]
    Task CreateAsync([Body] ProjectForm form, CancellationToken cancellationToken);

    /// <summary>A project's edit page.</summary>
    [Get("/api/admin/projects/{projectId}")]
    Task<ProjectEditDto> GetProjectAsync(int projectId, CancellationToken cancellationToken);

    /// <summary>The project changed; 404 for a project that does not exist, 400 with the form's messages.</summary>
    [Post("/api/admin/projects/{projectId}")]
    Task<ProjectSavedDto> UpdateAsync(int projectId, [Body] ProjectForm form, CancellationToken cancellationToken);

    /// <summary>The project removed, its tickets moved to the project chosen.</summary>
    [Post("/api/admin/projects/{projectId}/delete")]
    Task<ProjectDeletedDto> DeleteAsync(int projectId, [Body] ReassignProject choice, CancellationToken cancellationToken);
}
