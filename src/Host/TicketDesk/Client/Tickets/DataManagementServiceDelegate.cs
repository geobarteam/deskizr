using System.Net;
using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client.Shared.Services;
using Refit;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

public sealed class DataManagementServiceDelegate(IDataManagementApi api) : IDataManagementServiceDelegate
{
    public Task<ServiceResult<bool>> RemoveDemoDataAsync(CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.RemoveDemoDataAsync(cancellationToken));

    public Task<ServiceResult<bool>> CreateDemoDataAsync(CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(async () =>
        {
            try
            {
                await api.CreateDemoDataAsync(cancellationToken);
                return true;
            }
            catch (ApiException exception) when (exception.StatusCode == HttpStatusCode.Forbidden)
            {
                // Out of demo mode the API refuses it (DEV-45): an answer the page shows, not a failure.
                return false;
            }
        });
}
