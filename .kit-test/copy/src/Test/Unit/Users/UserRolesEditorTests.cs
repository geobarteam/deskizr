using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client.Users;
using Microsoft.JSInterop;
using NSubstitute;
using Shouldly;

namespace Deskizr.Test.Unit.Users;

/// <summary>
/// P-020: the user page's roles list holds the browser's script module from its start to its release (as the owner ruled for P-012 and
/// P-019, a stand-in for the browser module).
/// </summary>
public sealed class UserRolesEditorTests : IDisposable
{
    private readonly IJSObjectReference module = Substitute.For<IJSObjectReference>();

    private readonly UserRolesEditor editor;

    public UserRolesEditorTests()
    {
        var js = Substitute.For<IJSRuntime>();
        js.InvokeAsync<IJSObjectReference>("import", Arg.Any<object?[]?>()).Returns(module);
        editor = new UserRolesEditor(js);
    }

    public void Dispose() => editor.Dispose();

    [Fact]
    [Trait("Item", "P-020")]
    public async Task Disposing_the_started_editor_releases_its_module_once()
    {
        await editor.StartAsync(Array.Empty<RoleOptionDto>(), [], "TdPendingUsers");
        await editor.DisposeAsync();
        await editor.DisposeAsync();

        await module.Received(1).DisposeAsync();
    }

    [Fact]
    [Trait("Item", "P-020")]
    public async Task The_roles_are_read_no_more_once_released()
    {
        await editor.StartAsync(Array.Empty<RoleOptionDto>(), [], "TdPendingUsers");

        await editor.DisposeAsync();

        (await Should.ThrowAsync<InvalidOperationException>(editor.ReadAsync)).Message.ShouldBe("The roles list is not started.");
    }
}
