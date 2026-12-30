using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client.Tickets;
using Microsoft.JSInterop;
using NSubstitute;

namespace Deskizr.Test.Unit.Tickets;

/// <summary>P-019: the settings page's lists release the browser's script module when disposed (the survivor at <c>ApplicationSettingsViewModels.cs:71</c>).</summary>
public sealed class ApplicationSettingsEditorTests
{
    [Fact]
    [Trait("Item", "P-019")]
    public async Task Disposing_the_started_editor_releases_its_module()
    {
        var module = Substitute.For<IJSObjectReference>();
        var js = Substitute.For<IJSRuntime>();
        js.InvokeAsync<IJSObjectReference>("import", Arg.Any<object?[]?>()).Returns(module);
        var editor = new ApplicationSettingsEditor(js);

        await editor.StartAsync(new ApplicationSettingsLists([], [], [], []), Array.Empty<RoleOptionDto>());
        await editor.DisposeAsync();
        await editor.DisposeAsync();

        await module.Received(1).DisposeAsync();
    }
}
