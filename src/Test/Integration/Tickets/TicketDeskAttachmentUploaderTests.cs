using Bunit;
using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client;
using Deskizr.Host.TicketDesk.Client.Tickets;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.JSInterop;
using NSubstitute;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>P-015: the upload area's module on the client's registrations, only the API client and the browser faked (written after the code, for the mutation check).</summary>
public sealed class TicketDeskAttachmentUploaderTests : BunitContext
{
    private readonly IFileApi _files = Substitute.For<IFileApi>();

    private readonly BunitJSModuleInterop _module;

    public TicketDeskAttachmentUploaderTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        Services.RemoveAll<IFileApi>();
        Services.AddSingleton(_files);
        JSInterop.Mode = JSRuntimeMode.Loose;
        _module = JSInterop.SetupModule("./js/ticket-file-uploader.js");
        _module.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    [Trait("Item", "P-015")]
    public async Task The_area_is_read_only_once_started_and_reads_the_removed_files()
    {
        var uploader = Services.GetRequiredService<IAttachmentUploader>();
        _module.Setup<string?>("removed").SetResult("a.txt,b.txt");

        (await Should.ThrowAsync<InvalidOperationException>(uploader.ReadRemovedAsync)).Message.ShouldBe("The upload area is not started.");
        await uploader.StopAsync();
        _module.VerifyNotInvoke("stop");
        await uploader.StartAsync(Guid.NewGuid(), null);

        (await uploader.ReadRemovedAsync()).ShouldBe("a.txt,b.txt");
    }

    /// <summary>A second start loads the module once and releases the first start's callbacks; an attachment info the API refuses shows no file.</summary>
    [Fact]
    [Trait("Item", "P-015")]
    public async Task A_second_start_keeps_the_module_and_releases_the_first_callbacks()
    {
        _files.GetAttachmentsInfoAsync(4, Arg.Any<CancellationToken>()).Returns(Task.FromException<AttachmentInfoDto[]>(new HttpRequestException("down")));
        var uploader = Services.GetRequiredService<IAttachmentUploader>();

        await uploader.StartAsync(Guid.NewGuid(), 4);
        var first = (DotNetObjectReference<AttachmentUploads>)_module.Invocations["start"][0].Arguments[0]!;
        await uploader.StartAsync(Guid.NewGuid(), 4);

        JSInterop.VerifyInvoke("import", 1);
        _module.Invocations["start"][0].Arguments[1].ShouldBe(Array.Empty<AttachmentInfoDto>());
        Should.Throw<ObjectDisposedException>(() => first.Value);
    }

    /// <summary>Released, the area stops nothing more and its callbacks are released.</summary>
    [Fact]
    [Trait("Item", "P-015")]
    public async Task Released_the_area_stops_nothing_and_releases_its_callbacks()
    {
        var uploader = Services.GetRequiredService<IAttachmentUploader>();
        await uploader.StartAsync(Guid.NewGuid(), null);
        var uploads = (DotNetObjectReference<AttachmentUploads>)_module.Invocations["start"][0].Arguments[0]!;

        await ((IAsyncDisposable)uploader).DisposeAsync();
        await uploader.StopAsync();

        _module.VerifyNotInvoke("stop");
        Should.Throw<ObjectDisposedException>(() => uploads.Value);
    }
}
