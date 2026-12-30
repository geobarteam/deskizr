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
/// P-019 on the client's real registrations with its real Refit client, only the network faked: each call goes to its route on the
/// configured address, and its answer is read back.
/// </summary>
public sealed class TicketDeskApplicationSettingsClientTests : BunitContext
{
    private readonly List<(HttpMethod Method, Uri? Uri, string? Body)> _requested = [];

    public TicketDeskApplicationSettingsClientTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.ConfigureAll<HttpClientFactoryOptions>(options => options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = new RecordingHandler(_requested)));
    }

    [Fact]
    [Trait("Item", "P-019")]
    public async Task Each_call_goes_to_its_route_and_its_answer_is_read()
    {
        var settings = Services.GetRequiredService<IApplicationSettingsServiceDelegate>();

        var page = await settings.GetAsync(CancellationToken.None);
        page.Error.ShouldBeNull();
        page.Value!.Settings.Categories.ShouldBe(["Software"]);
        page.Value.Roles.ShouldBe([new RoleOptionDto("TdPendingUsers", "Pending Approval")]);
        (await settings.UpdateAsync(new ApplicationSettingsForm { DefaultTextEditorType = "pagedown", Categories = ["Billing"] }, CancellationToken.None))
            .Value!.Settings.DefaultTextEditorType.ShouldBe("summernote");

        _requested.ShouldBe([
            (HttpMethod.Get, new Uri("https://localhost:7028/api/admin/application-settings"), null),
            (HttpMethod.Post, new Uri("https://localhost:7028/api/admin/application-settings"),
                """{"allowInternalUsersToEditPriority":false,"allowInternalUsersToEditTags":false,"allowInternalUsersToSetOwner":false,"allowInternalUsersToSetAssigned":false,"defaultTextEditorType":"pagedown","ticketTypes":[],"categories":["Billing"],"priorities":[],"defaultRoles":[]}"""),
        ]);
    }

    private sealed class RecordingHandler(List<(HttpMethod Method, Uri? Uri, string? Body)> requested) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            requested.Add((request.Method, request.RequestUri, body));
            const string Answer = """
                {"settings":{"allowInternalUsersToEditTags":true,"defaultTextEditorType":"summernote","ticketTypes":[],"categories":["Software"],"priorities":[],"defaultRoles":[]},
                 "roles":[{"name":"TdPendingUsers","displayName":"Pending Approval"}]}
                """;
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(Answer, Encoding.UTF8, "application/json") };
        }
    }
}
