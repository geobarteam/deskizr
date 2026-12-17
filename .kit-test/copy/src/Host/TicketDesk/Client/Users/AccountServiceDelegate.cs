using Deskizr.Contracts.Users;
using Deskizr.Host.TicketDesk.Client.Shared.Services;

namespace Deskizr.Host.TicketDesk.Client.Users;

/// <summary>What a form's post came to: done (with its value), or the messages of its refusal.</summary>
public sealed record FormResult<T>(T? Value, IReadOnlyList<string> Errors);

/// <summary>The API's calls of the signed-in user's own account, each answering a result in place of an exception.</summary>
public interface IAccountServiceDelegate
{
    Task<ServiceResult<ProfileDto>> GetProfileAsync(CancellationToken cancellationToken);

    Task<FormResult<SessionDto>> ChangePasswordAsync(ChangePassword command, CancellationToken cancellationToken);

    Task<FormResult<bool>> EditProfileAsync(EditProfile command, CancellationToken cancellationToken);
}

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
