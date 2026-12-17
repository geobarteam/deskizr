using Refit;

namespace Deskizr.Contracts.Tickets;

/// <summary>The project selection's API for every signed-in user (roadmap item P-009, DEV-10): the route equals the controller's.</summary>
public interface INavigationApi
{
    /// <summary>The project menu of the user.</summary>
    [Get("/api/navigation/project-menu")]
    Task<ProjectMenuDto> GetProjectMenuAsync(CancellationToken cancellationToken);

    /// <summary>Keeps the project chosen, when it exists or is 0; 204 either way, as the original redirects either way.</summary>
    [Post("/api/navigation/change-project")]
    Task ChangeProjectAsync([Body] ChangeProject command, CancellationToken cancellationToken);
}
