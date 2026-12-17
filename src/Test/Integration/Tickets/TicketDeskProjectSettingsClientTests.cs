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

/// <summary>
/// P-018 on the client's real registrations with its real Refit client, only the network faked: each call goes to its route on the
/// configured address, and its answer is read back.
/// </summary>
public sealed class TicketDeskProjectSettingsClientTests : BunitContext
{
    private readonly List<(HttpMethod Method, Uri? Uri, string? Body)> _requested = [];

    public TicketDeskProjectSettingsClientTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.ConfigureAll<HttpClientFactoryOptions>(options => options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = new RecordingHandler(_requested)));
    }

    [Fact]
    [Trait("Item", "P-018")]
    public async Task Each_call_goes_to_its_route_and_its_answer_is_read()
    {
        var projects = Services.GetRequiredService<IProjectSettingsServiceDelegate>();

        var list = await projects.GetProjectsAsync(CancellationToken.None);
        list.Error.ShouldBeNull();
        list.Value!.Single().ShouldBe(new ProjectListItemDto(1, "Default", "Default project", 37));
        (await projects.CreateAsync(new ProjectForm { ProjectName = "Alpha" }, CancellationToken.None)).ShouldBeEmpty();
        (await projects.GetProjectAsync(2, CancellationToken.None)).Value!.Project.ShouldBe(new ProjectDetailsDto(2, "NullSoft", null));
        (await projects.UpdateAsync(2, new ProjectForm { ProjectName = "Beta" }, CancellationToken.None)).Value.ShouldBe(new ProjectSavedDto(true));
        (await projects.DeleteAsync(2, new ReassignProject { ReassignTo = 1 }, CancellationToken.None)).Value.ShouldBe(new ProjectDeletedDto(true));

        _requested.ShouldBe([
            (HttpMethod.Get, new Uri("https://localhost:7028/api/admin/projects"), null),
            (HttpMethod.Post, new Uri("https://localhost:7028/api/admin/projects"), """{"projectName":"Alpha","projectDescription":null}"""),
            (HttpMethod.Get, new Uri("https://localhost:7028/api/admin/projects/2"), null),
            (HttpMethod.Post, new Uri("https://localhost:7028/api/admin/projects/2"), """{"projectName":"Beta","projectDescription":null}"""),
            (HttpMethod.Post, new Uri("https://localhost:7028/api/admin/projects/2/delete"), """{"reassignTo":1}""")]);
    }

    private sealed class RecordingHandler(List<(HttpMethod Method, Uri? Uri, string? Body)> requested) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            requested.Add((request.Method, request.RequestUri, body));
            var path = request.RequestUri!.AbsolutePath;
            var answer = (request.Method.Method, path) switch
            {
                ("GET", "/api/admin/projects") => """[{"projectId":1,"projectName":"Default","projectDescription":"Default project","numberOfTickets":37}]""",
                ("GET", _) => """{"project":{"projectId":2,"projectName":"NullSoft","projectDescription":null},"enableDelete":true,"reassignList":[]}""",
                ("POST", "/api/admin/projects/2") => """{"saved":true}""",
                ("POST", "/api/admin/projects/2/delete") => """{"backToList":true}""",
                _ => null,
            };
            return answer is null
                ? new HttpResponseMessage(HttpStatusCode.NoContent)
                : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(answer, Encoding.UTF8, "application/json") };
        }
    }
}
