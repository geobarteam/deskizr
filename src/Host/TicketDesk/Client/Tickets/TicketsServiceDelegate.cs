using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client.Shared.Services;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>The tickets' calls to the API, each answering a result in place of an exception.</summary>
public interface ITicketsServiceDelegate
{
    /// <summary>The tag picker's suggestions for <paramref name="term"/> (roadmap item P-007).</summary>
    Task<ServiceResult<TagSuggestionDto[]>> GetTagListAsync(string? term, CancellationToken cancellationToken);

    /// <summary>One page of one of the user's lists, or of the first list of the user's role without a name (roadmap item P-008).</summary>
    Task<ServiceResult<TicketListDto>> GetTicketListAsync(string? listName, int page, CancellationToken cancellationToken);

    /// <summary>The filter bar's post; the list's first page.</summary>
    Task<ServiceResult<TicketListDto>> FilterTicketListAsync(FilterTicketList command, CancellationToken cancellationToken);

    /// <summary>A header's click; the page the command names.</summary>
    Task<ServiceResult<TicketListDto>> SortTicketListAsync(SortTicketList command, CancellationToken cancellationToken);

    /// <summary>Every list of the user back to its defaults.</summary>
    Task<ServiceResult<bool>> ResetTicketListsAsync(CancellationToken cancellationToken);
}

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
