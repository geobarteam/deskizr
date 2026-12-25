using Deskizr.Contracts.Users;
using Deskizr.Host.TicketDesk.Client.Shared.Services;

namespace Deskizr.Host.TicketDesk.Client.Users;

public sealed class AccountServiceDelegate(IAccountApi api) : IAccountServiceDelegate
{
    public Task<ServiceResult<ProfileDto>> GetProfileAsync(CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.GetProfileAsync(cancellationToken));

    public async Task<FormResult<SessionDto>> ChangePasswordAsync(ChangePassword command, CancellationToken cancellationToken)
    {
        SessionDto? session = null;
        var errors = await ServiceCalls.RefusalAsync(async () => session = await api.ChangePasswordAsync(command, cancellationToken));
        return new FormResult<SessionDto>(session, errors);
    }

    public async Task<FormResult<bool>> EditProfileAsync(EditProfile command, CancellationToken cancellationToken)
    {
        var errors = await ServiceCalls.RefusalAsync(() => api.EditProfileAsync(command, cancellationToken));
        return new FormResult<bool>(errors.Count == 0, errors);
    }
}
