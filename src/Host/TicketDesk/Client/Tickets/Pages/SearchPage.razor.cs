using Deskizr.Host.TicketDesk.Client.Shared;
using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Tickets.Pages;

public sealed partial class SearchPage
{
    /// <summary>The terms last asked for by an address; none before the first.</summary>
    private (string? PathTerm, string? QueryTerm)? _address;

    private bool _focusHeading;

    [Inject]
    private ISearchViewModel ViewModel { get; set; } = default!; // set by the injection

    [Inject]
    private IBrowserDocument Document { get; set; } = default!; // set by the injection

    /// <summary>The term of the address's path, <c>/search/{term}</c>.</summary>
    [Parameter]
    public string? PathTerm { get; set; }

    /// <summary>The term of the address's query, <c>/search?term=</c>, as the quick search box sends it.</summary>
    [SupplyParameterFromQuery(Name = "term")]
    public string? QueryTerm { get; set; }

    // The router's FocusOnNavigate focuses the heading of another page, not of this one under another address: a second search.
    protected override Task OnParametersSetAsync()
    {
        _focusHeading = _address is not null && _address != (PathTerm, QueryTerm);
        _address = (PathTerm, QueryTerm);
        return ViewModel.LoadAsync(PathTerm ?? QueryTerm, CancellationToken.None);
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_focusHeading)
        {
            _focusHeading = false;
            await Document.FocusMainHeadingAsync();
        }
    }
}
