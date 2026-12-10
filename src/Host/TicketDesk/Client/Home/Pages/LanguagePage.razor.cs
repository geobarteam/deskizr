using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Home.Pages;

public sealed partial class LanguagePage
{
    /// <summary>The culture's name, the original's <c>name</c> parameter, as given.</summary>
    [SupplyParameterFromQuery(Name = "name")]
    public string? Name { get; set; }

    [Inject]
    private ILanguageViewModel ViewModel { get; set; } = default!;

    protected override Task OnInitializedAsync() => ViewModel.ChooseAsync(Name);
}
