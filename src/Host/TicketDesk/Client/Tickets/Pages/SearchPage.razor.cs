using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Tickets.Pages;

public sealed partial class SearchPage
{
    [Inject]
    private ISearchViewModel ViewModel { get; set; } = default!;

    /// <summary>The term of the address's path, <c>/search/{term}</c>.</summary>
    [Parameter]
    public string? PathTerm { get; set; }

    /// <summary>The term of the address's query, <c>/search?term=</c>, as the quick search box sends it.</summary>
    [SupplyParameterFromQuery(Name = "term")]
    public string? QueryTerm { get; set; }

    protected override Task OnParametersSetAsync() => ViewModel.LoadAsync(PathTerm ?? QueryTerm, CancellationToken.None);
}
