using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Users.Pages;

public sealed partial class ManagePage
{
    [Inject]
    private IManageViewModel ViewModel { get; set; } = default!;

    /// <summary>The outcome to name, as the original's <c>message</c> after a redirect (<c>?Message=ChangePasswordSuccess</c>).</summary>
    [SupplyParameterFromQuery(Name = "Message")]
    public string? Message { get; set; }
}
