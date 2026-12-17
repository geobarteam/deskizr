using Deskizr.Contracts.Users;
using Deskizr.Host.TicketDesk.Client.Shared.Services;

namespace Deskizr.Host.TicketDesk.Client.Users;

/// <summary>The user administration's calls to the API (roadmap item P-020), answering a result in place of an exception.</summary>
public interface IUserAdministrationServiceDelegate
{
    Task<ServiceResult<UserListDto>> GetUsersAsync(int page, CancellationToken cancellationToken);

    Task<ServiceResult<UserEditDto>> GetUserAsync(string id, CancellationToken cancellationToken);

    /// <summary>The API's refusal, each message for the validation summary; none when the account was saved.</summary>
    Task<IReadOnlyList<string>> UpdateAsync(string id, UserAccountForm account, CancellationToken cancellationToken);

    Task<ServiceResult<UserDeletedDto>> DeleteAsync(string id, CancellationToken cancellationToken);

    /// <summary>The API's refusal, each message for the validation summary; none when the user was created.</summary>
    Task<IReadOnlyList<string>> CreateAsync(Register user, CancellationToken cancellationToken);
}

public sealed class UserAdministrationServiceDelegate(IUserAdministrationApi api) : IUserAdministrationServiceDelegate
{
    public Task<ServiceResult<UserListDto>> GetUsersAsync(int page, CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.GetUsersAsync(page, cancellationToken));

    public Task<ServiceResult<UserEditDto>> GetUserAsync(string id, CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.GetUserAsync(id, cancellationToken));

    public Task<IReadOnlyList<string>> UpdateAsync(string id, UserAccountForm account, CancellationToken cancellationToken) =>
        ServiceCalls.RefusalAsync(() => api.UpdateAsync(id, account, cancellationToken));

    public Task<ServiceResult<UserDeletedDto>> DeleteAsync(string id, CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.DeleteAsync(id, cancellationToken));

    public Task<IReadOnlyList<string>> CreateAsync(Register user, CancellationToken cancellationToken) =>
        ServiceCalls.RefusalAsync(() => api.CreateAsync(user, cancellationToken));
}
