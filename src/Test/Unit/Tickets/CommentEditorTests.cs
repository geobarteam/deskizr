using Deskizr.Host.TicketDesk.Client.Tickets;
using Microsoft.JSInterop;
using NSubstitute;

namespace Deskizr.Test.Unit.Tickets;

/// <summary>P-012: the comment editor releases the browser's script module when it is disposed (the survivor at <c>TicketEditor.cs:120</c>).</summary>
public sealed class CommentEditorTests
{
    [Fact]
    [Trait("Item", "P-012")]
    public async Task Disposing_the_started_editor_releases_its_module()
    {
        var module = Substitute.For<IJSObjectReference>();
        var js = Substitute.For<IJSRuntime>();
        js.InvokeAsync<IJSObjectReference>("import", Arg.Any<object?[]?>()).Returns(module);
        var editor = new CommentEditor(js);

        await editor.StartAsync(isHtml: true);
        await editor.DisposeAsync();
        await editor.DisposeAsync();

        await module.Received(1).InvokeAsync<Microsoft.JSInterop.Infrastructure.IJSVoidResult>(
            "startComment", Arg.Is<object?[]?>(arguments => Equals(arguments![2], "wmd-input-activity"))); // the editor always sends its arguments
        await module.Received(1).DisposeAsync();
    }
}
