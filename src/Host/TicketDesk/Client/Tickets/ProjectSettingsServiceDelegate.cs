using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client.Shared.Services;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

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
