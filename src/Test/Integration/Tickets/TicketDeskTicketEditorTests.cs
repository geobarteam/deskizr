using Bunit;
using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client;
using Deskizr.Host.TicketDesk.Client.Tickets;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.JSInterop;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>P-011: the editors' script driven through the real <c>TicketEditor</c>, the browser faked: what it starts, reads and asks.</summary>
public sealed class TicketDeskTicketEditorTests : BunitContext
{
    private readonly ITicketsApi _tickets = Substitute.For<ITicketsApi>();

    public TicketDeskTicketEditorTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        Services.RemoveAll<ITicketsApi>();
        Services.AddSingleton(_tickets);
        JSInterop.Mode = JSRuntimeMode.Strict;
    }

    [Fact]
    [Trait("Item", "P-011")]
    public async Task The_editor_starts_the_script_reads_it_and_suggests_the_tags_of_the_api()
    {
        System.Globalization.CultureInfo.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo("pt-BR");
        var module = JSInterop.SetupModule("./js/ticket-editor.js");
        module.SetupVoid("start", _ => true).SetVoidResult();
        module.Setup<TicketEditorValues>("read").SetResult(new TicketEditorValues("d", "t", "1", "2", "3"));
        module.SetupVoid("stop").SetVoidResult();
        _tickets.GetTagListAsync("pri", Arg.Any<CancellationToken>()).Returns([new TagSuggestionDto("printer", "printer")]);
        var editor = Services.GetRequiredService<ITicketEditor>();

        await editor.StartAsync(isHtml: false, allowTags: true, hasDates: false);
        var values = await editor.ReadAsync();
        var start = module.VerifyInvoke("start");
        var suggestions = await ((DotNetObjectReference<TagSuggestions>)start.Arguments[3]!).Value.SuggestTagsAsync("pri");
        await ((IAsyncDisposable)editor).DisposeAsync();

        start.Arguments.Take(3).ShouldBe([false, true, "pt-BR"]);
        start.Arguments.Skip(4).ShouldBe([false, "wmd-input-ticketDetails"]);
        values.ShouldBe(new TicketEditorValues("d", "t", "1", "2", "3"));
        suggestions.ShouldBe([new TagSuggestionDto("printer", "printer")]);
        module.VerifyInvoke("stop");
    }

    /// <summary>
    /// A start again keeps the module and the suggestions' reference; a dispose releases the reference; the values are refused before a
    /// start; a tag list that fails suggests nothing (written after the code, for the mutation check).
    /// </summary>
    [Fact]
    [Trait("Item", "P-011")]
    public async Task The_editor_keeps_its_module_releases_it_and_refuses_a_read_before_its_start()
    {
        var module = JSInterop.SetupModule("./js/ticket-editor.js");
        module.SetupVoid("start", _ => true).SetVoidResult();
        module.SetupVoid("stop").SetVoidResult();
        _tickets.GetTagListAsync("pri", Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException("down"));
        var editor = Services.GetRequiredService<ITicketEditor>();

        (await Should.ThrowAsync<InvalidOperationException>(editor.ReadAsync)).Message.ShouldBe("The editors are not started.");
        await editor.StopAsync();
        await editor.StartAsync(isHtml: true, allowTags: true, hasDates: true);
        await editor.StartAsync(isHtml: true, allowTags: false, hasDates: true);
        var starts = module.Invocations["start"];
        var reference = (DotNetObjectReference<TagSuggestions>)starts[0].Arguments[3]!;
        var suggestions = await reference.Value.SuggestTagsAsync("pri");
        await ((IAsyncDisposable)editor).DisposeAsync();

        JSInterop.Invocations["import"].Count.ShouldBe(1);
        starts.Count.ShouldBe(2);
        starts[0].Arguments[4].ShouldBe(true);
        starts[1].Arguments[3].ShouldBeSameAs(reference);
        suggestions.ShouldBeEmpty();
        Should.Throw<ObjectDisposedException>(() => reference.Value);
        module.VerifyInvoke("stop", calledTimes: 1);
    }
}
