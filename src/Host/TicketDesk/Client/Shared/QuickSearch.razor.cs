using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Shared;

public sealed partial class QuickSearch
{
    private string? _term;

    [Inject]
    private NavigationManager Navigation { get; set; } = default!; // set by the injection

    private void Search()
    {
        var term = _term ?? string.Empty;
        _term = null;
        Navigation.NavigateTo($"/search?term={Uri.EscapeDataString(term)}");
    }
}
