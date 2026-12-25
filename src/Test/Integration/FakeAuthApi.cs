using System.Net;
using Deskizr.Contracts.Users;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using Refit;

namespace Deskizr.Test.Integration;

/// <summary>
/// The sign-in API faked for a page test (BR-13): the layout asks it who is signed in (roadmap item P-004). By default an anonymous
/// visitor (401) and no demo mode; a test sets another user with <see cref="SignedIn"/>.
/// </summary>
public static class FakeAuthApi
{
    public static IAuthApi AddFakeAuthApi(this IServiceCollection services)
    {
        var api = Substitute.For<IAuthApi>();
        api.GetCurrentUserAsync(Arg.Any<CancellationToken>()).Returns(_ => Response<CurrentUserDto>(HttpStatusCode.Unauthorized, null));
        api.GetSignInOptionsAsync(Arg.Any<CancellationToken>()).Returns(new SignInOptionsDto(DemoMode: false, RegisterEnabled: false));
        services.RemoveAll<IAuthApi>();
        services.AddSingleton(api);
        return api;
    }

    public static void SignedIn(this IAuthApi api, CurrentUserDto user)
    {
        ArgumentNullException.ThrowIfNull(api);
        api.GetCurrentUserAsync(Arg.Any<CancellationToken>()).Returns(_ => Response(HttpStatusCode.OK, user));
    }

    /// <summary>An answer of the API with its status and its content.</summary>
    public static IApiResponse<T> Response<T>(HttpStatusCode status, T? content) =>
        new ApiResponse<T>(new HttpResponseMessage(status) { RequestMessage = new HttpRequestMessage() }, content, new RefitSettings());
}
