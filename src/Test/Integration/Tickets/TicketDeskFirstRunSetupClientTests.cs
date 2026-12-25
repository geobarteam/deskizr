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

/// <summary>P-024 on the client's real registrations with its real Refit client, only the network faked: the state is read and create-database posted on their routes (DEV-7).</summary>
public sealed class TicketDeskFirstRunSetupClientTests : BunitContext
{
    private readonly List<(HttpMethod Method, Uri? Uri, string? Body)> _requested = [];

    public TicketDeskFirstRunSetupClientTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.ConfigureAll<HttpClientFactoryOptions>(options => options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = new RecordingHandler(_requested)));
    }

    [Fact]
    [Trait("Item", "P-024")]
    public async Task The_state_is_read_and_create_database_is_posted_on_their_routes()
    {
        var setup = Services.GetRequiredService<IFirstRunSetupServiceDelegate>();

        var state = await setup.GetStateAsync(CancellationToken.None);
        var created = await setup.CreateDatabaseAsync(new CreateDatabase { Email = "owner@example.com", Password = "Setup-Pass1", DisplayName = "Site Owner" }, CancellationToken.None);

        state.Value.ShouldBe(new DatabaseStateDto(true, false, false, "Express Edition", true, "localhost", null, false, "Deskizr", null, null));
        created.ShouldBeEmpty();
        _requested.ShouldBe([
            (HttpMethod.Get, new Uri("https://localhost:7028/api/first-run-setup"), null),
            (HttpMethod.Post, new Uri("https://localhost:7028/api/first-run-setup/create-database"), """{"email":"owner@example.com","password":"Setup-Pass1","displayName":"Site Owner"}""")]);
    }

    private sealed class RecordingHandler(List<(HttpMethod Method, Uri? Uri, string? Body)> requested) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            requested.Add((request.Method, request.RequestUri, request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken)));
            return request.Method == HttpMethod.Get
                ? new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(
                        """{"setupEnabled":true,"databaseExists":false,"isDatabaseReady":false,"dbEdition":"Express Edition","isLocalDb":true,"serverName":"localhost","sqlInstance":null,"isFileDatabase":false,"databaseName":"Deskizr","azureWebSiteName":null,"azureSqlService":null}""",
                        Encoding.UTF8,
                        "application/json"),
                }
                : new HttpResponseMessage(HttpStatusCode.NoContent);
        }
    }
}
