using Refit;

namespace Deskizr.Contracts.Tickets;

/// <summary>The tickets' API for the ticket users (internal, help desk, administrators): the route equals the controller's.</summary>
public interface ITicketsApi
{
    /// <summary>At most 10 distinct tag names that start with the term, for the tag picker (the original's <c>/auto-complete/tag-list</c>).</summary>
    [Get("/api/auto-complete/tag-list")]
    Task<TagSuggestionDto[]> GetTagListAsync([Query] string? term, CancellationToken cancellationToken);

    /// <summary>One page of one of the user's lists, or of the first list of the user's role without a list name; 404 for a list the user has not.</summary>
    [Get("/api/tickets/list")]
    Task<TicketListDto> GetTicketListAsync([Query] string? listName, [Query] int page, CancellationToken cancellationToken);

    /// <summary>The filter bar's post, kept in the user's settings; answers the list's first page.</summary>
    [Post("/api/tickets/filter")]
    Task<TicketListDto> FilterTicketListAsync([Body] FilterTicketList command, CancellationToken cancellationToken);

    /// <summary>A header's click, kept in the user's settings; answers the list's page the command names.</summary>
    [Post("/api/tickets/sort")]
    Task<TicketListDto> SortTicketListAsync([Body] SortTicketList command, CancellationToken cancellationToken);

    /// <summary>Every list of the user back to its defaults; 204.</summary>
    [Post("/api/tickets/reset-user-lists")]
    Task ResetTicketListsAsync(CancellationToken cancellationToken);
}
