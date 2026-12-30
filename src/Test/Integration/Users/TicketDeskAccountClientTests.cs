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
/// P-005: the account API's client on the client's real registrations with its real Refit client, only the network faked: the routes
/// and the JSON both ways, the refusal's field messages read from the problem details.
/// </summary>
public sealed class TicketDeskAccountClientTests : BunitContext
{
    private readonly AccountNetwork _network = new();

    public TicketDeskAccountClientTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        Services.ConfigureAll<HttpClientFactoryOptions>(options => options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = _network));
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    [Trait("Item", "P-005")]
    public async Task The_account_calls_take_their_routes_and_read_the_answers()
    {
        var account = Services.GetRequiredService<IAccountServiceDelegate>();

        (await account.GetProfileAsync(CancellationToken.None)).Value.ShouldBe(new ProfileDto("pat", "pat@elsewhere.test", "Pat Doe"));
        (await account.ChangePasswordAsync(new ChangePassword { OldPassword = "old", NewPassword = "abcdefg", ConfirmPassword = "abcdefg" }, CancellationToken.None))
            .Value!.Token.ShouldBe("the-token");
        (await account.EditProfileAsync(new EditProfile { Email = "pat@elsewhere.test", DisplayName = "Pat" }, CancellationToken.None))
            .Errors.ShouldBe(["The Username field is required."]);

        _network.Requests.ShouldBe([
            ("GET https://localhost:7028/api/account/profile", null),
            ("POST https://localhost:7028/api/account/change-password", """{"oldPassword":"old","newPassword":"abcdefg","confirmPassword":"abcdefg"}"""),
            ("POST https://localhost:7028/api/account/edit-profile", """{"userName":null,"email":"pat@elsewhere.test","displayName":"Pat"}"""),
        ]);
    }

    /// <summary>The network: it answers each route of the account API as the API does, and keeps what was asked.</summary>
    private sealed class AccountNetwork : HttpMessageHandler
    {
        public List<(string Line, string? Body)> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            Requests.Add(($"{request.Method} {request.RequestUri}", body));
            return request.RequestUri!.AbsolutePath switch
            {
                "/api/account/profile" => Json(request, HttpStatusCode.OK, """{"userName":"pat","email":"pat@elsewhere.test","displayName":"Pat Doe"}""", "application/json"),
                "/api/account/change-password" => Json(request, HttpStatusCode.OK, """{"token":"the-token","expires":"2026-12-24T00:00:00+00:00","persistent":false}""", "application/json"),
                _ => Json(request, HttpStatusCode.BadRequest, """{"title":"One or more validation errors occurred.","status":400,"errors":{"UserName":["The Username field is required."]}}""", "application/problem+json"),
            };
        }

        private static HttpResponseMessage Json(HttpRequestMessage request, HttpStatusCode status, string json, string mediaType) =>
            new(status) { RequestMessage = request, Content = new StringContent(json, Encoding.UTF8, mediaType) };
    }
}
