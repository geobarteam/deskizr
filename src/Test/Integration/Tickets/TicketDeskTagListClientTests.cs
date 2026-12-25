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
/// P-007 on the client's real registrations with its real Refit client, only the network faked: the tag picker's suggestions are
/// asked of the API's tag-list route with the term, on the configured address, and read through the client's own JSON context.
/// </summary>
public sealed class TicketDeskTagListClientTests : BunitContext
{
    private readonly RecordingHandler _network = new();

    public TicketDeskTagListClientTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        // The browser's storage holds no session token; the network stands in for every client's primary handler.
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.ConfigureAll<HttpClientFactoryOptions>(options => options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = _network));
    }

    [Theory]
    [Trait("Item", "P-007")]
    [InlineData("p0 b", "https://localhost:7028/api/auto-complete/tag-list?term=p0%20b")]
    [InlineData("", "https://localhost:7028/api/auto-complete/tag-list?term=")]
    [InlineData(null, "https://localhost:7028/api/auto-complete/tag-list")]
    public async Task The_suggestions_are_asked_of_the_tag_list_route_with_the_term(string? term, string expected)
    {
        var result = await Services.GetRequiredService<ITicketsServiceDelegate>().GetTagListAsync(term, CancellationToken.None);

        result.Error.ShouldBeNull();
        result.Value.ShouldBe([new TagSuggestionDto("p007-b", "p007-b"), new TagSuggestionDto("p007-c", "p007-c")]);
        _network.Requested.ShouldBe([new Uri(expected)]);
    }

    /// <summary>The network: it answers the API's JSON for two tags and keeps what was asked.</summary>
    private sealed class RecordingHandler : HttpMessageHandler
    {
        public List<Uri?> Requested { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requested.Add(request.RequestUri);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""[{"id":"p007-b","text":"p007-b"},{"id":"p007-c","text":"p007-c"}]""", Encoding.UTF8, "application/json"),
            });
        }
    }
}
