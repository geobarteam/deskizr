using Deskizr.Contracts.Users;
using Deskizr.Host.TicketDesk.Client.Shared.Services;

namespace Deskizr.Host.TicketDesk.Client.Users;

public sealed class UserAdministrationServiceDelegate(IUserAdministrationApi api) : IUserAdministrationServiceDelegate
{
    public Task<ServiceResult<UserListDto>> GetUsersAsync(int page, CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.GetUsersAsync(page, cancellationToken));

    public Task<ServiceResult<UserEditDto>> GetUserAsync(string id, CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.GetUserAsync(id, cancellationToken));

    public Task<IReadOnlyList<string>> UpdateAsync(string id, UserAccountForm account, CancellationToken cancellationToken) =>
        ServiceCalls.RefusalAsync(() => api.UpdateAsync(id, account, cancellationToken));

    public async Task<UserDeleteOutcome> DeleteAsync(string id, CancellationToken cancellationToken)
    {
        UserDeletedDto? deleted = null;
        var refusal = await ServiceCalls.RefusalAsync(async () => deleted = await api.DeleteAsync(id, cancellationToken));
        return new UserDeleteOutcome(deleted, refusal);
    }

    public Task<IReadOnlyList<string>> CreateAsync(Register user, CancellationToken cancellationToken) =>
        ServiceCalls.RefusalAsync(() => api.CreateAsync(user, cancellationToken));
}
