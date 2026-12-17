using System.Net;
using Deskizr.Contracts.Users;
using Deskizr.Host.TicketDesk.Client.Users;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Refit;
using Shouldly;

namespace Deskizr.Test.Unit.Users;

/// <summary>P-004: the client's sign-in calls when the API answers something else or cannot be reached: never an exception to the page.</summary>
public sealed class AuthServiceDelegateTests
{
    private readonly IAuthApi _api = Substitute.For<IAuthApi>();

    [Theory]
    [Trait("Item", "P-004")]
    [InlineData(HttpStatusCode.OK, SignInOutcome.Failed)]
    [InlineData(HttpStatusCode.InternalServerError, SignInOutcome.Failed)]
    [InlineData(HttpStatusCode.Unauthorized, SignInOutcome.Failed)]
    public async Task A_sign_in_answered_otherwise_or_without_a_session_failed(HttpStatusCode status, SignInOutcome outcome)
    {
        _api.SignInAsync(Arg.Any<SignIn>(), Arg.Any<CancellationToken>()).Returns(Response<SessionDto>(status, null));

        (await new AuthServiceDelegate(_api).SignInAsync(new SignIn(), CancellationToken.None)).ShouldBe((outcome, null));
    }

    [Fact]
    [Trait("Item", "P-004")]
    public async Task A_sign_in_the_network_refused_failed()
    {
        _api.SignInAsync(Arg.Any<SignIn>(), Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException("refused"));

        (await new AuthServiceDelegate(_api).SignInAsync(new SignIn(), CancellationToken.None)).ShouldBe((SignInOutcome.Failed, null));
    }

    [Fact]
    [Trait("Item", "P-004")]
    public async Task Who_is_signed_in_is_nobody_when_the_network_refuses()
    {
        _api.GetCurrentUserAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException("refused"));

        (await new AuthServiceDelegate(_api).GetCurrentUserAsync(CancellationToken.None)).ShouldBeNull();
    }

    [Fact]
    [Trait("Item", "P-004")]
    public async Task Who_is_signed_in_is_the_user_the_api_answers()
    {
        var user = new CurrentUserDto("pat", "Pat", []);
        _api.GetCurrentUserAsync(Arg.Any<CancellationToken>()).Returns(Response(HttpStatusCode.OK, user));

        (await new AuthServiceDelegate(_api).GetCurrentUserAsync(CancellationToken.None)).ShouldBe(user);
    }

    [Fact]
    [Trait("Item", "P-004")]
    public async Task No_demo_users_are_shown_when_the_api_cannot_say()
    {
        _api.GetSignInOptionsAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException("refused"));

        (await new AuthServiceDelegate(_api).IsDemoModeAsync(CancellationToken.None)).ShouldBeFalse();
    }

    [Fact]
    [Trait("Item", "P-006")]
    public async Task No_register_link_is_shown_when_the_api_cannot_say()
    {
        _api.GetSignInOptionsAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException("refused"));

        (await new AuthServiceDelegate(_api).IsRegisterEnabledAsync(CancellationToken.None)).ShouldBeFalse();
    }

    private static ApiResponse<T> Response<T>(HttpStatusCode status, T? content) =>
        new ApiResponse<T>(new HttpResponseMessage(status) { RequestMessage = new HttpRequestMessage() }, content, new RefitSettings());
}
