using Bunit;
using Deskizr.Host.TicketDesk.Client;
using Deskizr.Host.TicketDesk.Client.Tickets;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>P-011: the editors' script driven through the real <c>TicketEditor</c>, the browser faked: what it starts and reads.</summary>
public sealed class TicketDeskTicketEditorTests : DesignSystemContext
{
    public TicketDeskTicketEditorTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        JSInterop.Mode = JSRuntimeMode.Strict;
    }

    [Fact]
    [Trait("Item", "P-011")]
    public async Task The_editor_starts_the_script_on_the_details_alone_and_reads_them()
    {
        System.Globalization.CultureInfo.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo("pt-BR");
        var module = JSInterop.SetupModule("./js/ticket-editor.js");
        module.SetupVoid("start", _ => true).SetVoidResult();
        module.Setup<TicketEditorValues>("read").SetResult(new TicketEditorValues("d"));
        module.SetupVoid("stop").SetVoidResult();
        var editor = Services.GetRequiredService<ITicketEditor>();

        await editor.StartAsync(isHtml: false);
        var values = await editor.ReadAsync();
        await ((IAsyncDisposable)editor).DisposeAsync();

        module.VerifyInvoke("start").Arguments.ShouldBe([false, "pt-BR", "wmd-input-ticketDetails"]); // no tags, no dates: the forms hold them themselves
        values.ShouldBe(new TicketEditorValues("d"));
        module.VerifyInvoke("stop");
    }

    /// <summary>
    /// A start again keeps the module; a dispose stops the editor; the values are refused before a start (written after the code, for the
    /// mutation check).
    /// </summary>
    [Fact]
    [Trait("Item", "P-011")]
    public async Task The_editor_keeps_its_module_releases_it_and_refuses_a_read_before_its_start()
    {
        var module = JSInterop.SetupModule("./js/ticket-editor.js");
        module.SetupVoid("start", _ => true).SetVoidResult();
        module.SetupVoid("stop").SetVoidResult();
        var editor = Services.GetRequiredService<ITicketEditor>();

        (await Should.ThrowAsync<InvalidOperationException>(editor.ReadAsync)).Message.ShouldBe("The editors are not started.");
        await editor.StopAsync();
        await editor.StartAsync(isHtml: true);
        await editor.StartAsync(isHtml: true);
        await ((IAsyncDisposable)editor).DisposeAsync();

        JSInterop.Invocations["import"].Count.ShouldBe(1);
        module.Invocations["start"].Count.ShouldBe(2);
        module.VerifyInvoke("stop", calledTimes: 1);
    }
}
