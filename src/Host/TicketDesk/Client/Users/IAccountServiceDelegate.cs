using Deskizr.Contracts.Users;
using Deskizr.Host.TicketDesk.Client.Shared.Services;

namespace Deskizr.Host.TicketDesk.Client.Users;

/// <summary>The API's calls of the signed-in user's own account, each answering a result in place of an exception.</summary>
public interface IAccountServiceDelegate
{
    Task<ServiceResult<ProfileDto>> GetProfileAsync(CancellationToken cancellationToken);

    Task<FormResult<SessionDto>> ChangePasswordAsync(ChangePassword command, CancellationToken cancellationToken);

    Task<FormResult<bool>> EditProfileAsync(EditProfile command, CancellationToken cancellationToken);
}
