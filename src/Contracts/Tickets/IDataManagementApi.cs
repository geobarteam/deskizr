using Refit;

namespace Deskizr.Contracts.Tickets;

/// <summary>
/// The demo data management's API for administrators (roadmap item P-025; the original's <c>DataManagementController</c>), its actions
/// POSTs (DEV-7): the route equals the controller's.
/// </summary>
public interface IDataManagementApi
{
    /// <summary>All data removed but the signed-in administrator and the Default project, then the start's seeds again (DEV-21); 204.</summary>
    [Post("/api/admin/data-management/remove-demo-data")]
    Task RemoveDemoDataAsync(CancellationToken cancellationToken);

    /// <summary>The demo data set up again, then the start's seeds again (DEV-21); 204.</summary>
    [Post("/api/admin/data-management/create-demo-data")]
    Task CreateDemoDataAsync(CancellationToken cancellationToken);
}
