using Bunit;
using Deskizr.Host.TicketDesk.Client;
using Deskizr.Host.TicketDesk.Client.Tickets;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using NSubstitute;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>P-015 and slice 11 of the spec DesignSystem: the upload area's files on the client's registrations and its real Refit client, with a network that answers nothing.</summary>
public sealed class TicketDeskAttachmentUploaderTests : BunitContext
{
    public TicketDeskAttachmentUploaderTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        Services.ConfigureAll<HttpClientFactoryOptions>(options => options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = new DeadNetwork()));
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    /// <summary>An API that cannot be reached, as when it ends the connection on a file that is too large: the file says it failed and can be taken away.</summary>
    [Fact]
    [Trait("Item", "P-015")]
    [Trait("AC", "AC-18")]
    public async Task A_file_the_network_loses_is_failed_and_can_be_taken_away()
    {
        var uploader = Services.GetRequiredService<IAttachmentUploader>();
        var file = Substitute.For<IBrowserFile>();
        file.Name.Returns("plan.txt");
        file.Size.Returns(1);
        file.OpenReadStream(Arg.Any<long>(), Arg.Any<CancellationToken>()).Returns(_ => new MemoryStream([1]));

        await uploader.StartAsync(Guid.NewGuid(), 4);
        uploader.Files.ShouldBeEmpty();
        await uploader.AddAsync(file);

        uploader.Files.Select(shown => (shown.Name, shown.State)).ShouldBe([("plan.txt", UploadFileState.Failed)]);

        await uploader.RemoveAsync(uploader.Files[0]);

        uploader.Files.ShouldBeEmpty();
    }

    /// <summary>A network on which no request arrives.</summary>
    private sealed class DeadNetwork : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            throw new HttpRequestException("No connection could be made");
    }
}
