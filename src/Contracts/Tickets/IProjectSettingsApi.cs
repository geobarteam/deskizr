using Refit;

namespace Deskizr.Contracts.Tickets;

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
