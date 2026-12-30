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

/// <summary>P-015: the file calls through the real Refit client, only the network faked: their routes and their JSON.</summary>
public sealed class TicketDeskFileClientTests : BunitContext
{
    private readonly FileNetwork _network = new();

    public TicketDeskFileClientTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        Services.ConfigureAll<HttpClientFactoryOptions>(options => options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = _network));
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    [Trait("Item", "P-015")]
    public async Task The_file_calls_take_their_routes_and_read_the_answers()
    {
        var fileCalls = Services.GetRequiredService<IAttachmentServiceDelegate>();
        var tempId = Guid.Parse("11111111-2222-3333-4444-555555555555");

        var uploaded = await fileCalls.UploadAsync(new AttachmentUpload(tempId, "a.txt", [1, 2]), CancellationToken.None);
        var deleted = await fileCalls.DeleteAsync(new DeletePendingAttachment(tempId, "a.txt"), CancellationToken.None);
        var info = await fileCalls.GetAttachmentsInfoAsync(4, CancellationToken.None);

        (uploaded.Error, uploaded.Value, deleted.Value).ShouldBe(((string?)null, true, true));
        info.Value.ShouldBe([new AttachmentInfoDto("a.txt", 2, true, "text/plain", "https://localhost:7028/api/file/4/a.txt")]);
        fileCalls.FileAddress(4, "a b.txt").ShouldBe("https://localhost:7028/api/file/4/a%20b.txt");
        _network.Requests.ShouldBe([
            """POST https://localhost:7028/api/file/upload {"tempId":"11111111-2222-3333-4444-555555555555","fileName":"a.txt","content":"AQI="}""",
            """POST https://localhost:7028/api/file/delete {"tempId":"11111111-2222-3333-4444-555555555555","fileName":"a.txt"}""",
            "GET https://localhost:7028/api/file/get-attachments-info?id=4",
        ]);
    }

    /// <summary>The network: it answers the routes as the API does and keeps what was asked.</summary>
    private sealed class FileNetwork : HttpMessageHandler
    {
        public List<string> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? string.Empty : " " + await request.Content.ReadAsStringAsync(cancellationToken);
            Requests.Add($"{request.Method} {request.RequestUri}{body}");
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                RequestMessage = request,
                Content = new StringContent(
                    request.Method == HttpMethod.Get ? """[{"name":"a.txt","size":2,"isAttached":true,"type":"text/plain","url":"/api/file/4/a.txt"}]""" : """{"message":""}""",
                    Encoding.UTF8,
                    "application/json"),
            };
        }
    }
}
