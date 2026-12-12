using System.Net;
using Deskizr.Contracts.Users;
using Deskizr.Host.TicketDesk.Client.Shared.Services;

namespace Deskizr.Host.TicketDesk.Client.Users;

/// <summary>What a sign-in came to.</summary>
public enum SignInOutcome
{
    SignedIn,

    /// <summary>A wrong user name or password, or a missing field: "Invalid login attempt."</summary>
    Invalid,

    LockedOut,

    /// <summary>The API could not be reached or answered something else.</summary>
    Failed,
}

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

public sealed class AuthServiceDelegate(IAuthApi api) : IAuthServiceDelegate
{
    public async Task<(SignInOutcome Outcome, SessionDto? Session)> SignInAsync(SignIn command, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await api.SignInAsync(command, cancellationToken);
            return response.StatusCode switch
            {
                HttpStatusCode.OK when response.Content is { } session => (SignInOutcome.SignedIn, session),
                HttpStatusCode.BadRequest => (SignInOutcome.Invalid, null),
                HttpStatusCode.Forbidden => (SignInOutcome.LockedOut, null),
                _ => (SignInOutcome.Failed, null),
            };
        }
        catch (HttpRequestException)
        {
            return (SignInOutcome.Failed, null);
        }
    }

    public Task<ServiceResult<bool>> SignOutAsync(CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.SignOutAsync(cancellationToken));

    public async Task<CurrentUserDto?> GetCurrentUserAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var response = await api.GetCurrentUserAsync(cancellationToken);
            return response.IsSuccessStatusCode ? response.Content : null;
        }
        catch (HttpRequestException)
        {
            return null;
        }
    }

    public async Task<bool> IsDemoModeAsync(CancellationToken cancellationToken) =>
        (await ServiceCalls.CallAsync(() => api.GetSignInOptionsAsync(cancellationToken))).Value?.DemoMode ?? false;

    public async Task<bool> IsRegisterEnabledAsync(CancellationToken cancellationToken) =>
        (await ServiceCalls.CallAsync(() => api.GetSignInOptionsAsync(cancellationToken))).Value?.RegisterEnabled ?? false;

    public async Task<FormResult<SessionDto>> RegisterAsync(Register command, CancellationToken cancellationToken)
    {
        SessionDto? session = null;
        var errors = await ServiceCalls.RefusalAsync(async () => session = await api.RegisterAsync(command, cancellationToken));
        return new FormResult<SessionDto>(session, errors);
    }
}
