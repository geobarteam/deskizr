using System.Net;
using System.Text;
using Bunit;
using Deskizr.Contracts.Users;
using Deskizr.Host.TicketDesk.Client;
using Deskizr.Host.TicketDesk.Client.Users;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using Shouldly;

namespace Deskizr.Test.Integration.Users;

/// <summary>
/// P-004: the sign-in API's client on the client's real registrations with its real Refit client, only the network faked: the routes,
/// the JSON both ways, and the session token sent as the bearer value once a sign-in kept it.
/// </summary>
public sealed class TicketDeskAuthClientTests : BunitContext
{
    private readonly RecordingHandler _network = new();

    public TicketDeskAuthClientTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        Services.ConfigureAll<HttpClientFactoryOptions>(options => options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = _network));
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    [Trait("Item", "P-004")]
    public async Task A_sign_in_posts_the_form_keeps_the_token_and_asks_who_is_signed_in_with_it()
    {
        var currentUser = Services.GetRequiredService<ICurrentUserService>();
        var auth = Services.GetRequiredService<IAuthServiceDelegate>();

        var (outcome, session) = await auth.SignInAsync(new SignIn { UserNameOrEmail = "pat", Password = "secret" }, CancellationToken.None);
        await currentUser.SignedInAsync(session!, CancellationToken.None);

        outcome.ShouldBe(SignInOutcome.SignedIn);
        currentUser.User.ShouldBe(new CurrentUserDto("pat", "Pat", ["TdInternalUsers"]), new CurrentUserComparer());
        _network.Requests.ShouldBe([
            ("POST https://localhost:7028/api/auth/sign-in", null, """{"userNameOrEmail":"pat","password":"secret","rememberMe":false}"""),
            ("GET https://localhost:7028/api/auth/me", "Bearer the-token", null),
        ]);
    }

    [Fact]
    [Trait("Item", "P-004")]
    public async Task The_sign_in_options_and_sign_out_take_their_routes()
    {
        var auth = Services.GetRequiredService<IAuthServiceDelegate>();

        (await auth.IsDemoModeAsync(CancellationToken.None)).ShouldBeTrue();
        (await auth.SignOutAsync(CancellationToken.None)).Value.ShouldBeTrue();

        _network.Requests.Select(request => request.Line).ShouldBe([
            "GET https://localhost:7028/api/auth/sign-in-options", "POST https://localhost:7028/api/auth/sign-out"]);
    }

    /// <summary>Compares the users by value, their roles included.</summary>
    private sealed class CurrentUserComparer : IEqualityComparer<CurrentUserDto?>
    {
        public bool Equals(CurrentUserDto? x, CurrentUserDto? y) =>
            x is not null && y is not null && x.UserName == y.UserName && x.DisplayName == y.DisplayName && x.Roles.SequenceEqual(y.Roles);

        public int GetHashCode(CurrentUserDto? obj) => 0;
    }

    /// <summary>The network: it answers each route of the sign-in API and keeps what was asked.</summary>
    private sealed class RecordingHandler : HttpMessageHandler
    {
        public List<(string Line, string? Authorization, string? Body)> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            Requests.Add(($"{request.Method} {request.RequestUri}", request.Headers.Authorization?.ToString(), body));
            var json = request.RequestUri!.AbsolutePath switch
            {
                "/api/auth/sign-in" => """{"token":"the-token","expires":"2099-01-01T00:00:00+00:00","persistent":false}""",
                "/api/auth/me" => """{"userName":"pat","displayName":"Pat","roles":["TdInternalUsers"]}""",
                "/api/auth/sign-in-options" => """{"demoMode":true}""",
                _ => null,
            };
            return json is null
                ? new HttpResponseMessage(HttpStatusCode.NoContent)
                : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        }
    }
}
