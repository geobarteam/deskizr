using Deskizr.Host.TicketDesk.Client.Tickets;
using Microsoft.JSInterop;
using NSubstitute;
using Shouldly;

namespace Deskizr.Test.Unit.Tickets;

/// <summary>P-015: the upload area releases the browser's script module when it is disposed, and is not read before it starts (written after the code, for the mutation check).</summary>
public sealed class AttachmentUploaderTests
{
    [Fact]
    [Trait("Item", "P-015")]
    public async Task Disposing_the_started_area_releases_its_module_once()
    {
        var module = Substitute.For<IJSObjectReference>();
        var js = Substitute.For<IJSRuntime>();
        js.InvokeAsync<IJSObjectReference>("import", Arg.Any<object?[]?>()).Returns(module);
        var uploader = new AttachmentUploader(js, Substitute.For<IAttachmentServiceDelegate>());

        await uploader.StartAsync(Guid.NewGuid(), null);
        await uploader.DisposeAsync();
        await uploader.DisposeAsync();

        await module.Received(1).DisposeAsync();
    }

    [Theory]
    [Trait("Item", "P-015")]
    [InlineData("a.txt,b.txt", "a.txt,b.txt")]
    [InlineData(null, "")]
    public async Task The_started_area_reads_the_removed_files_from_its_script(string? answered, string removed)
    {
        var module = Substitute.For<IJSObjectReference>();
        module.InvokeAsync<string?>("removed", Arg.Any<object?[]?>()).Returns(answered);
        var js = Substitute.For<IJSRuntime>();
        js.InvokeAsync<IJSObjectReference>("import", Arg.Any<object?[]?>()).Returns(module);
        var uploader = new AttachmentUploader(js, Substitute.For<IAttachmentServiceDelegate>());
        await uploader.StartAsync(Guid.NewGuid(), null);

        (await uploader.ReadRemovedAsync()).ShouldBe(removed);
    }

    [Fact]
    [Trait("Item", "P-015")]
    public async Task The_area_is_not_read_before_it_starts()
    {
        var uploader = new AttachmentUploader(Substitute.For<IJSRuntime>(), Substitute.For<IAttachmentServiceDelegate>());

        var refused = await Should.ThrowAsync<InvalidOperationException>(uploader.ReadRemovedAsync);

        refused.Message.ShouldBe("The upload area is not started.");
    }
}
