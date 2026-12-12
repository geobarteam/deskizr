using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Users.Pages;

public sealed partial class ChangePasswordPage
{
    [Inject]
    private IChangePasswordViewModel ViewModel { get; set; } = default!;

    protected override void OnInitialized() => ViewModel.Load();

    private Task SubmitAsync() => ViewModel.SubmitAsync(CancellationToken.None);
}
