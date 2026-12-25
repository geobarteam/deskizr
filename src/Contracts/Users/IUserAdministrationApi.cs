using Refit;

namespace Deskizr.Contracts.Users;

/// <summary>
/// The user administration's API for administrators (roadmap item P-020; the original's <c>UserAdministrationController</c>), its posts
/// JSON requests (DEV-7); the routes equal the controller's. The new user form is the register form (the original's
/// <c>UserRegisterViewModel</c> serves both).
/// </summary>
public interface IUserAdministrationApi
{
    [Get("/api/admin/users")]
    Task<UserListDto> GetUsersAsync([Query] int page, CancellationToken cancellationToken);

    [Get("/api/admin/users/{id}")]
    Task<UserEditDto> GetUserAsync(string id, CancellationToken cancellationToken);

    /// <summary>204; 400 with the message of each refusal as problem details.</summary>
    [Post("/api/admin/users/{id}")]
    Task UpdateAsync(string id, [Body] UserAccountForm account, CancellationToken cancellationToken);

    [Post("/api/admin/users/{id}/delete")]
    Task<UserDeletedDto> DeleteAsync(string id, CancellationToken cancellationToken);

    /// <summary>204; 400 with the message of each refusal as problem details.</summary>
    [Post("/api/admin/new-user")]
    Task CreateAsync([Body] Register user, CancellationToken cancellationToken);
}
