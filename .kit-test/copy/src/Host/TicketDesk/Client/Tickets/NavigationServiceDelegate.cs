using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client.Shared.Services;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>The project selection's calls to the API (roadmap item P-009), each answering a result in place of an exception.</summary>
public interface INavigationServiceDelegate
{
    /// <summary>The project menu of the signed-in user.</summary>
    Task<ServiceResult<ProjectMenuDto>> GetProjectMenuAsync(CancellationToken cancellationToken);

    /// <summary>The project chosen in the menu, kept in the user's settings.</summary>
    Task<ServiceResult<bool>> ChangeProjectAsync(ChangeProject command, CancellationToken cancellationToken);
}

public sealed class NavigationServiceDelegate(INavigationApi api) : INavigationServiceDelegate
{
    public Task<ServiceResult<ProjectMenuDto>> GetProjectMenuAsync(CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.GetProjectMenuAsync(cancellationToken));

    public Task<ServiceResult<bool>> ChangeProjectAsync(ChangeProject command, CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.ChangeProjectAsync(command, cancellationToken));
}
