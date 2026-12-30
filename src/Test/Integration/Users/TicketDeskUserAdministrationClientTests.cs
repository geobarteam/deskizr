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
/// P-020 on the client's real registrations with its real Refit client, only the network faked: each call goes to its route on the
/// configured address, and its answer is read back.
/// </summary>
public sealed class TicketDeskUserAdministrationClientTests : BunitContext
{
    private readonly List<(HttpMethod Method, Uri? Uri, string? Body)> _requested = [];

    public TicketDeskUserAdministrationClientTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.ConfigureAll<HttpClientFactoryOptions>(options => options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = new RecordingHandler(_requested)));
    }

    [Fact]
    [Trait("Item", "P-020")]
    public async Task Each_call_goes_to_its_route_and_its_answer_is_read()
    {
        var users = Services.GetRequiredService<IUserAdministrationServiceDelegate>();

        (await users.GetUsersAsync(2, CancellationToken.None)).Value!.Users.Single().DisplayName.ShouldBe("Zed Zimmer");
        (await users.GetUserAsync("u1", CancellationToken.None)).Value!.Account!.Roles.ShouldBe(["TdPendingUsers"]);
        (await users.UpdateAsync("u1", new UserAccountForm { Id = "u1", DisplayName = "Zed", Roles = ["TdHelpDeskUsers"] }, CancellationToken.None)).ShouldBeEmpty();
        (await users.DeleteAsync("u1", CancellationToken.None)).Deleted!.BackToList.ShouldBeTrue();
        (await users.CreateAsync(new Register { UserName = "zed" }, CancellationToken.None)).ShouldBeEmpty();

        _requested.Select(request => (request.Method, request.Uri)).ShouldBe([
            (HttpMethod.Get, new Uri("https://localhost:7028/api/admin/users?page=2")),
            (HttpMethod.Get, new Uri("https://localhost:7028/api/admin/users/u1")),
            (HttpMethod.Post, new Uri("https://localhost:7028/api/admin/users/u1")),
            (HttpMethod.Post, new Uri("https://localhost:7028/api/admin/users/u1/delete")),
            (HttpMethod.Post, new Uri("https://localhost:7028/api/admin/new-user")),
        ]);
        _requested[2].Body.ShouldBe("""{"id":"u1","userName":null,"email":null,"displayName":"Zed","isLocked":false,"isDisabled":false,"roles":["TdHelpDeskUsers"]}""");
        _requested[4].Body.ShouldBe("""{"userName":"zed","email":null,"password":null,"confirmPassword":null,"displayName":null}""");
    }

    private sealed class RecordingHandler(List<(HttpMethod Method, Uri? Uri, string? Body)> requested) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            requested.Add((request.Method, request.RequestUri, body));
            var answer = request.RequestUri!.AbsolutePath switch
            {
                "/api/admin/users" => """{"users":[{"id":"z1","userName":"zed","displayName":"Zed Zimmer","roles":[],"isLocked":false}],"page":2,"pageCount":2}""",
                "/api/admin/users/u1" when request.Method == HttpMethod.Get =>
                    """{"account":{"id":"u1","userName":"zed","email":"zed@example.org","displayName":"Zed","isLocked":false,"isDisabled":false,"roles":["TdPendingUsers"]},"lockoutEndUtc":null,"roles":[]}""",
                "/api/admin/users/u1/delete" => """{"backToList":true}""",
                _ => null,
            };
            return answer is null
                ? new HttpResponseMessage(HttpStatusCode.NoContent)
                : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(answer, Encoding.UTF8, "application/json") };
        }
    }
}
