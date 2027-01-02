using Bunit;
using Deskizr.Host.TicketDesk.Client;
using Deskizr.Host.TicketDesk.Client.Tickets;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>P-012: the comment editor's module on the client's registrations, only the browser faked (written after the code, for the mutation check).</summary>
public sealed class TicketDeskCommentEditorTests : BunitContext
{
    public TicketDeskCommentEditorTests()
    {
        System.Globalization.CultureInfo.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo("en-US");
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    [Trait("Item", "P-012")]
    public async Task The_editor_is_read_only_once_started_and_stops_nothing_once_released()
    {
        var module = JSInterop.SetupModule("./js/ticket-editor.js");
        module.Mode = JSRuntimeMode.Loose;
        var editor = Services.GetRequiredService<ICommentEditor>();

        await Should.ThrowAsync<InvalidOperationException>(editor.ReadAsync);
        await editor.StartAsync(isHtml: false);
        await ((IAsyncDisposable)editor).DisposeAsync();
        await editor.StopAsync();

        module.VerifyInvoke("startComment").Arguments.ShouldBe([false, "en-US", "wmd-input-activity"]);
        module.VerifyNotInvoke("stopComment");
    }
}
