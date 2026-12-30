using System.Net;
using Bunit;
using Deskizr.Host.TicketDesk.Client;
using Deskizr.Host.TicketDesk.Client.Tickets;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// P-025 on the client's real registrations with its real Refit client, only the network faked: each action is posted to its route on the
/// configured address (DEV-7).
/// </summary>
public sealed class TicketDeskDataManagementClientTests : BunitContext
{
    private readonly List<(HttpMethod Method, Uri? Uri)> _requested = [];

    public TicketDeskDataManagementClientTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.ConfigureAll<HttpClientFactoryOptions>(options => options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = new RecordingHandler(_requested)));
    }

    [Fact]
    [Trait("Item", "P-025")]
    [Trait("Deviation", "DEV-7")]
    public async Task Each_action_is_posted_to_its_route()
    {
        var manager = Services.GetRequiredService<IDataManagementServiceDelegate>();

        (await manager.RemoveDemoDataAsync(CancellationToken.None)).Error.ShouldBeNull();
        (await manager.CreateDemoDataAsync(CancellationToken.None)).Error.ShouldBeNull();

        _requested.ShouldBe([
            (HttpMethod.Post, new Uri("https://localhost:7028/api/admin/data-management/remove-demo-data")),
            (HttpMethod.Post, new Uri("https://localhost:7028/api/admin/data-management/create-demo-data"))]);
    }

    private sealed class RecordingHandler(List<(HttpMethod Method, Uri? Uri)> requested) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            requested.Add((request.Method, request.RequestUri));
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent));
        }
    }
}
