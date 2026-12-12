using System.Net;
using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client.Shared.Services;
using Refit;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>A ticket page's calls to the API (roadmap item P-010), each answering a result in place of an exception.</summary>
public interface ITicketServiceDelegate
{
    /// <summary>The ticket, or a null value for a ticket that does not exist.</summary>
    Task<ServiceResult<TicketDto?>> GetTicketAsync(int ticketId, CancellationToken cancellationToken);

    /// <summary>The watch button: whether the user watches the ticket after it.</summary>
    Task<ServiceResult<TicketSubscriptionDto>> ChangeSubscriptionAsync(int ticketId, CancellationToken cancellationToken);
}

public sealed class TicketServiceDelegate(ITicketApi api) : ITicketServiceDelegate
{
    public Task<ServiceResult<TicketDto?>> GetTicketAsync(int ticketId, CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync<TicketDto?>(async () =>
        {
            try
            {
                return await api.GetTicketAsync(ticketId, cancellationToken);
            }
            catch (ApiException exception) when (exception.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }
        });

    public Task<ServiceResult<TicketSubscriptionDto>> ChangeSubscriptionAsync(int ticketId, CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.ChangeSubscriptionAsync(ticketId, cancellationToken));
}
