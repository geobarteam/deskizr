using System.Net;
using System.Text;
using Bunit;
using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client;
using Deskizr.Host.TicketDesk.Client.Tickets;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>P-009: the project selection's calls through the real Refit client, only the network faked: their routes and their JSON.</summary>
public sealed class TicketDeskProjectMenuClientTests : BunitContext
{
    private readonly MenuNetwork _network = new();

    public TicketDeskProjectMenuClientTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        Services.ConfigureAll<HttpClientFactoryOptions>(options => options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = _network));
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    [Trait("Item", "P-009")]
    public async Task The_project_selection_calls_take_their_routes_and_read_the_answers()
    {
        var navigation = Services.GetRequiredService<INavigationServiceDelegate>();

        var menu = await navigation.GetProjectMenuAsync(CancellationToken.None);
        var changed = await navigation.ChangeProjectAsync(new ChangeProject(2), CancellationToken.None);

        menu.Error.ShouldBeNull();
        menu.Value.ShouldNotBeNull();
        menu.Value.SelectedProjectId.ShouldBe(2);
        menu.Value.Projects.ShouldBe([new ProjectMenuItemDto(1, "Default"), new ProjectMenuItemDto(2, "NullSoft")]);
        changed.Value.ShouldBeTrue();
        _network.Requests.ShouldBe([
            ("GET https://localhost:7028/api/navigation/project-menu", null),
            ("POST https://localhost:7028/api/navigation/change-project", """{"projectId":2}"""),
        ]);
    }

    /// <summary>The network: it answers both routes as the API does, and keeps what was asked.</summary>
    private sealed class MenuNetwork : HttpMessageHandler
    {
        public List<(string Line, string? Body)> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            Requests.Add(($"{request.Method} {request.RequestUri}", body));
            return request.Method == HttpMethod.Post
                ? new HttpResponseMessage(HttpStatusCode.NoContent) { RequestMessage = request }
                : new HttpResponseMessage(HttpStatusCode.OK)
                {
                    RequestMessage = request,
                    Content = new StringContent(
                        """{"selectedProjectId":2,"projects":[{"projectId":1,"projectName":"Default"},{"projectId":2,"projectName":"NullSoft"}]}""",
                        Encoding.UTF8,
                        "application/json"),
                };
        }
    }
}
