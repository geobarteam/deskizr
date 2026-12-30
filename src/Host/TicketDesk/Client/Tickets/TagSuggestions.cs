using Deskizr.Contracts.Tickets;
using Microsoft.JSInterop;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>The tag picker's suggestions, asked by the script (<c>ticket-tags.js</c>) of the API's tag list, as the original's picker asks its own.</summary>
public sealed class TagSuggestions(ITicketsServiceDelegate tickets)
{
    [JSInvokable]
    public async Task<TagSuggestionDto[]> SuggestTagsAsync(string term) =>
        (await tickets.GetTagListAsync(term, CancellationToken.None)).Value ?? [];
}
