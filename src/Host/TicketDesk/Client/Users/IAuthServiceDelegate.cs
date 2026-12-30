using Deskizr.Contracts.Users;
using Deskizr.Host.TicketDesk.Client.Shared.Services;

namespace Deskizr.Host.TicketDesk.Client.Users;

/// <summary>The API's sign-in calls, each answering a result in place of an exception.</summary>
public interface IAuthServiceDelegate
{
    Task<(SignInOutcome Outcome, SessionDto? Session)> SignInAsync(SignIn command, CancellationToken cancellationToken);

    Task<ServiceResult<bool>> SignOutAsync(CancellationToken cancellationToken);

    /// <summary>The signed-in user; null for an anonymous visitor, and when the API cannot say.</summary>
    Task<CurrentUserDto?> GetCurrentUserAsync(CancellationToken cancellationToken);

    /// <summary>Whether the sign-in page shows the demo users (the API's demo mode); false when the API cannot say.</summary>
    Task<bool> IsDemoModeAsync(CancellationToken cancellationToken);

    /// <summary>Whether registration is on (the API's setting, roadmap item P-006); false when the API cannot say.</summary>
    Task<bool> IsRegisterEnabledAsync(CancellationToken cancellationToken);

    /// <summary>A visitor registers: the new user's session, or the messages of the refusal.</summary>
    Task<FormResult<SessionDto>> RegisterAsync(Register command, CancellationToken cancellationToken);
}
