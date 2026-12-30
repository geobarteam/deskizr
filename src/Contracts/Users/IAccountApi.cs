using Refit;

namespace Deskizr.Contracts.Users;

/// <summary>The signed-in user's own account (roadmap item P-005, DEV-7: JSON requests): the routes equal the controller's.</summary>
public interface IAccountApi
{
    [Get("/api/account/profile")]
    Task<ProfileDto> GetProfileAsync(CancellationToken cancellationToken);

    /// <summary>200 with the session, kept for the browser session; 400 with the message of each refusal as problem details.</summary>
    [Post("/api/account/change-password")]
    Task<SessionDto> ChangePasswordAsync([Body] ChangePassword command, CancellationToken cancellationToken);

    /// <summary>204; 400 with the message of each refusal as problem details.</summary>
    [Post("/api/account/edit-profile")]
    Task EditProfileAsync([Body] EditProfile command, CancellationToken cancellationToken);
}
