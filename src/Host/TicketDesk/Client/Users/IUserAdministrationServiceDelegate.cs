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

    /// <summary>The API's answer, or its refusal's messages for the validation summary (a demo account in demo mode, DEV-46).</summary>
    Task<UserDeleteOutcome> DeleteAsync(string id, CancellationToken cancellationToken);

    /// <summary>The API's refusal, each message for the validation summary; none when the user was created.</summary>
    Task<IReadOnlyList<string>> CreateAsync(Register user, CancellationToken cancellationToken);
}
