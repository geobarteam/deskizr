using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Users.Pages;

public sealed partial class NewUserPage
{
    [Inject]
    private INewUserViewModel ViewModel { get; set; } = default!;
}
