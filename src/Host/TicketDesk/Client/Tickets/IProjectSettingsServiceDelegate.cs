using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client.Shared.Services;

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
