using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;
using HomeText = Deskizr.Contracts.Localization.Views.Home.Index;

namespace Deskizr.Host.TicketDesk.Client.Home.Pages;

public sealed partial class HomePage
{
    [Inject]
    private IHomeViewModel ViewModel { get; set; } = default!;

    /// <summary>The welcome as plain text: the page header takes no markup, and the original's text sets "(beta)" in a span.</summary>
    private static string Welcome => Tag().Replace(HomeText.Welcome, string.Empty);

    protected override Task OnInitializedAsync() => ViewModel.LoadAsync(CancellationToken.None);

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex Tag();
}
