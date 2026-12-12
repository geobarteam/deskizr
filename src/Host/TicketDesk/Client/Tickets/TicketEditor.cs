using System.Globalization;
using Deskizr.Contracts.Tickets;
using Microsoft.JSInterop;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>What the editors hold when the form is sent: the details, the tags, and the three dates as typed or picked.</summary>
public sealed record TicketEditorValues(string? Details, string? TagList, string? DueDate, string? TargetDate, string? ResolutionDate);

/// <summary>
/// The new ticket form's editors in the browser (roadmap item P-011, DEV-27): the original's scripts kept through JavaScript interop
/// (<c>wwwroot/js/ticket-editor.js</c>): summernote or the Markdown editor for the details, the tag picker, the date pickers.
/// </summary>
public interface ITicketEditor
{
    /// <summary>Starts the editors on the form's elements: summernote when <paramref name="isHtml"/>, the tag picker when <paramref name="allowTags"/>.</summary>
    Task StartAsync(bool isHtml, bool allowTags);

    /// <summary>The editors' values.</summary>
    Task<TicketEditorValues> ReadAsync();

    /// <summary>Takes the editors off the page's elements, when the page goes (a scoped service lives as long as the client in the browser).</summary>
    Task StopAsync();
}

/// <summary>
/// The editors' script as a module of the page's life: started with the editor of the settings, the tag picker when the form shows tags,
/// the visitor's culture (summernote's and the picker's texts), and the tag suggestions; read when the form is sent; stopped when the page
/// goes.
/// </summary>
public sealed class TicketEditor(IJSRuntime js, ITicketsServiceDelegate tickets) : ITicketEditor, IAsyncDisposable, IDisposable
{
    private IJSObjectReference? module;

    private DotNetObjectReference<TagSuggestions>? suggestions;

    public async Task StartAsync(bool isHtml, bool allowTags)
    {
        module ??= await js.InvokeAsync<IJSObjectReference>("import", "./js/ticket-editor.js");
        suggestions ??= DotNetObjectReference.Create(new TagSuggestions(tickets));
        await module.InvokeVoidAsync("start", isHtml, allowTags, CultureInfo.CurrentUICulture.Name, suggestions);
    }

    public async Task<TicketEditorValues> ReadAsync() =>
        await (module ?? throw new InvalidOperationException("The editors are not started.")).InvokeAsync<TicketEditorValues>("read");

    public async Task StopAsync()
    {
        if (module is not null)
        {
            await module.InvokeVoidAsync("stop");
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (module is not null)
        {
            await StopAsync();
            await module.DisposeAsync();
            module = null;
        }

        Dispose();
    }

    public void Dispose()
    {
        suggestions?.Dispose();
        suggestions = null;
    }
}

/// <summary>The tag picker's suggestions, asked by the script (<c>ticket-tags.js</c>) of the API's tag list, as the original's picker asks its own.</summary>
public sealed class TagSuggestions(ITicketsServiceDelegate tickets)
{
    [JSInvokable]
    public async Task<TagSuggestionDto[]> SuggestTagsAsync(string term) =>
        (await tickets.GetTagListAsync(term, CancellationToken.None)).Value ?? [];
}
