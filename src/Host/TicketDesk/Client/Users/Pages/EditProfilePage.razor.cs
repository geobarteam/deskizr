using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Users.Pages;

public sealed partial class EditProfilePage
{
    [Inject]
    private IEditProfileViewModel ViewModel { get; set; } = default!;

    protected override Task OnInitializedAsync() => ViewModel.LoadAsync(CancellationToken.None);

    private Task SubmitAsync() => ViewModel.SubmitAsync(CancellationToken.None);
}
