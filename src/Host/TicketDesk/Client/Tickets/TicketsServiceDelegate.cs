using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client.Shared.Services;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>The tickets' calls to the API, each answering a result in place of an exception.</summary>
public interface ITicketsServiceDelegate
{
    /// <summary>The tag picker's suggestions for <paramref name="term"/> (roadmap item P-007).</summary>
    Task<ServiceResult<TagSuggestionDto[]>> GetTagListAsync(string? term, CancellationToken cancellationToken);
}

public sealed class TicketsServiceDelegate(ITicketsApi api) : ITicketsServiceDelegate
{
    public Task<ServiceResult<TagSuggestionDto[]>> GetTagListAsync(string? term, CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.GetTagListAsync(term, cancellationToken));
}
