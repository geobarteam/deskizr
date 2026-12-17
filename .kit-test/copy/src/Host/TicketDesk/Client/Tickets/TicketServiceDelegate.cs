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

    /// <summary>The new ticket form of the user (roadmap item P-011).</summary>
    Task<ServiceResult<NewTicketFormDto>> GetNewTicketFormAsync(CancellationToken cancellationToken);

    /// <summary>The ticket created, or the API's refusal: each message with its field, empty for a message of the whole form.</summary>
    Task<FieldResult<CreatedTicketDto>> CreateTicketAsync(NewTicket ticket, CancellationToken cancellationToken);

    /// <summary>The form of an activity on the ticket (roadmap item P-012).</summary>
    Task<ServiceResult<TicketActivityFormDto>> GetActivityFormAsync(int ticketId, string activity, CancellationToken cancellationToken);

    /// <summary>The activity performed: true; false when the API refuses it for the ticket's state and the user's role.</summary>
    Task<ServiceResult<bool>> PerformActivityAsync(int ticketId, string activity, TicketActivityValues values, CancellationToken cancellationToken);

    /// <summary>Edit's post (roadmap item P-013): done, or the API's refusal, each message with its field, empty for one of the whole form.</summary>
    Task<FieldResult<bool>> EditTicketAsync(int ticketId, TicketActivityValues values, CancellationToken cancellationToken);
}

public sealed class TicketServiceDelegate(ITicketApi api) : ITicketServiceDelegate
{
    public Task<ServiceResult<NewTicketFormDto>> GetNewTicketFormAsync(CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.GetNewTicketFormAsync(cancellationToken));

    public async Task<FieldResult<CreatedTicketDto>> CreateTicketAsync(NewTicket ticket, CancellationToken cancellationToken)
    {
        CreatedTicketDto? created = null;
        var errors = await ServiceCalls.FieldRefusalAsync(async () => created = await api.CreateTicketAsync(ticket, cancellationToken));
        return new FieldResult<CreatedTicketDto>(created, errors);
    }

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

    public Task<ServiceResult<TicketActivityFormDto>> GetActivityFormAsync(int ticketId, string activity, CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.GetActivityFormAsync(ticketId, activity, cancellationToken));

    public Task<ServiceResult<bool>> PerformActivityAsync(int ticketId, string activity, TicketActivityValues values, CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(async () =>
        {
            try
            {
                await api.PerformActivityAsync(ticketId, activity, values, cancellationToken);
                return true;
            }
            catch (ApiException exception) when (exception.StatusCode == HttpStatusCode.Forbidden)
            {
                return false;
            }
        });

    public async Task<FieldResult<bool>> EditTicketAsync(int ticketId, TicketActivityValues values, CancellationToken cancellationToken)
    {
        var errors = await ServiceCalls.FieldRefusalAsync(() => api.PerformActivityAsync(ticketId, "EditTicketInfo", values, cancellationToken));
        return new FieldResult<bool>(errors.Count == 0, errors);
    }

    public Task<ServiceResult<TicketSubscriptionDto>> ChangeSubscriptionAsync(int ticketId, CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.ChangeSubscriptionAsync(ticketId, cancellationToken));
}
