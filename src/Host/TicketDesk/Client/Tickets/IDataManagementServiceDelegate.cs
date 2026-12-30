using Deskizr.Host.TicketDesk.Client.Shared.Services;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>The demo data management's calls to the API (roadmap item P-025), answering a result in place of an exception.</summary>
public interface IDataManagementServiceDelegate
{
    /// <summary>All data removed but the signed-in administrator.</summary>
    Task<ServiceResult<bool>> RemoveDemoDataAsync(CancellationToken cancellationToken);

    /// <summary>The demo data set up again: true, or false when the API refuses it out of demo mode (403, DEV-45).</summary>
    Task<ServiceResult<bool>> CreateDemoDataAsync(CancellationToken cancellationToken);
}
