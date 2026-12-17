using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Users.Pages;

public sealed partial class UsersPage
{
    [Parameter]
    public int? Page { get; set; }

    [Inject]
    private IUserListViewModel ViewModel { get; set; } = default!;

    protected override Task OnParametersSetAsync() => ViewModel.LoadAsync(Page ?? 1);
}
