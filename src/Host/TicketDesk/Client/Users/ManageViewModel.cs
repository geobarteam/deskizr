using ControllerStrings = Deskizr.Contracts.Localization.Controllers.Strings;

namespace Deskizr.Host.TicketDesk.Client.Users;

public sealed class ManageViewModel : IManageViewModel
{
    public string? StatusMessage(string? message) =>
        Enum.TryParse<AccountMessageId>(message, ignoreCase: true, out var id) ? id switch
        {
            AccountMessageId.ChangePasswordSuccess => ControllerStrings.ChangePasswordSuccess,
            AccountMessageId.ProfileSaveSuccess => ControllerStrings.ProfileSaveSuccess,
            AccountMessageId.Error => ControllerStrings.Error,
            _ => null,
        } : null;
}
