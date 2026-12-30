using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Tickets.Pages;

public sealed partial class FirstRunSetupPage
{
    [Inject]
    private IFirstRunSetupViewModel ViewModel { get; set; } = default!;

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    /// <summary>With the setup off, home, as the original's <c>WhenSetupEnabled</c> sends every setup action there.</summary>
    protected override async Task OnInitializedAsync()
    {
        if (!await ViewModel.LoadAsync())
        {
            Navigation.NavigateTo("/", replace: true);
        }
    }
}
