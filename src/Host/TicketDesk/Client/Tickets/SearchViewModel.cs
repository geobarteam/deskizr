using Deskizr.Contracts.Tickets;
using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

public sealed class SearchViewModel(ISearchServiceDelegate search, NavigationManager navigation) : ISearchViewModel
{
    public void OpenTicket(int ticketId) => navigation.NavigateTo($"/ticket/{ticketId}");

    public SearchResultsDto? Results { get; private set; }

    public async Task LoadAsync(string? term, CancellationToken cancellationToken)
    {
        Results = null;
        if (string.IsNullOrEmpty(term))
        {
            return;
        }

        var found = await search.SearchAsync(term, cancellationToken);
        Results = found.Error is null ? found.Value : throw new InvalidOperationException(found.Error);
    }
}
