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
/// P-017 on the client's real registrations with its real Refit client, only the network faked: each action is posted to its route on the
/// configured address.
/// </summary>
public sealed class TicketDeskSearchManagerClientTests : BunitContext
{
    private readonly List<(HttpMethod Method, Uri? Uri)> _requested = [];

    public TicketDeskSearchManagerClientTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.ConfigureAll<HttpClientFactoryOptions>(options => options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = new RecordingHandler(_requested)));
    }

    [Fact]
    [Trait("Item", "P-017")]
    public async Task Each_action_is_posted_to_its_route()
    {
        var search = Services.GetRequiredService<ISearchManagerServiceDelegate>();

        (await search.RemoveIndexAsync(CancellationToken.None)).Error.ShouldBeNull();
        (await search.PopulateIndexAsync(CancellationToken.None)).Error.ShouldBeNull();

        _requested.ShouldBe([
            (HttpMethod.Post, new Uri("https://localhost:7028/api/admin/search-manager/remove-index")),
            (HttpMethod.Post, new Uri("https://localhost:7028/api/admin/search-manager/populate-index"))]);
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
