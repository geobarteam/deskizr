using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client.Shared.Services;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

public sealed class TicketsServiceDelegate(ITicketsApi api) : ITicketsServiceDelegate
{
    public Task<ServiceResult<TagSuggestionDto[]>> GetTagListAsync(string? term, CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.GetTagListAsync(term, cancellationToken));

    public Task<ServiceResult<TicketListDto>> GetTicketListAsync(string? listName, int page, CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.GetTicketListAsync(listName, page, cancellationToken));

    public Task<ServiceResult<TicketListDto>> FilterTicketListAsync(FilterTicketList command, CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.FilterTicketListAsync(command, cancellationToken));

    public Task<ServiceResult<TicketListDto>> SortTicketListAsync(SortTicketList command, CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.SortTicketListAsync(command, cancellationToken));

    public Task<ServiceResult<bool>> ResetTicketListsAsync(CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.ResetTicketListsAsync(cancellationToken));
}
