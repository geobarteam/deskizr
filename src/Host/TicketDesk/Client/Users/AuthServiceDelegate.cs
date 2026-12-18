using System.Net;
using Deskizr.Contracts.Users;
using Deskizr.Host.TicketDesk.Client.Shared.Services;

namespace Deskizr.Host.TicketDesk.Client.Users;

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
