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
    private IJSObjectReference? _module;

    private DotNetObjectReference<TagSuggestions>? _suggestions;

    public async Task StartAsync(bool isHtml, bool allowTags)
    {
        _module ??= await js.InvokeAsync<IJSObjectReference>("import", "./js/ticket-editor.js");
        _suggestions ??= DotNetObjectReference.Create(new TagSuggestions(tickets));
        await _module.InvokeVoidAsync("start", isHtml, allowTags, CultureInfo.CurrentUICulture.Name, _suggestions);
    }

    public async Task<TicketEditorValues> ReadAsync() =>
        await (_module ?? throw new InvalidOperationException("The editors are not started.")).InvokeAsync<TicketEditorValues>("read");

    public async Task StopAsync()
    {
        if (_module is not null)
        {
            await _module.InvokeVoidAsync("stop");
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_module is not null)
        {
            await StopAsync();
            await _module.DisposeAsync();
            _module = null;
        }

        Dispose();
    }

    public void Dispose()
    {
        _suggestions?.Dispose();
        _suggestions = null;
    }
}

/// <summary>
/// An activity's comment editor in the browser (roadmap item P-012, DEV-27): the original's <c>editTicket.configureCommentEditor</c>
/// (<c>Scripts/ticketdesk/edit-ticket.js:100-160</c>) kept through JavaScript interop: summernote or the Markdown editor on the form's
/// <c>wmd-input-activity</c>.
/// </summary>
public interface ICommentEditor
{
    /// <summary>Starts the editor on the form's comment: summernote when <paramref name="isHtml"/>, the Markdown editor otherwise.</summary>
    Task StartAsync(bool isHtml);

    /// <summary>The comment as the editor holds it, empty when it holds nothing.</summary>
    Task<string> ReadAsync();

    /// <summary>Takes the editor off the form, which the page then removes.</summary>
    Task StopAsync();
}

/// <summary>The comment editor's script, the module of the new ticket form's editors (<c>wwwroot/js/ticket-editor.js</c>).</summary>
public sealed class CommentEditor(IJSRuntime js) : ICommentEditor, IAsyncDisposable, IDisposable
{
    /// <summary>A container disposed synchronously holds no module to release: the browser's runtime keeps none past the page.</summary>
    public void Dispose() => _module = null;

    private IJSObjectReference? _module;

    public async Task StartAsync(bool isHtml)
    {
        _module ??= await js.InvokeAsync<IJSObjectReference>("import", "./js/ticket-editor.js");
        await _module.InvokeVoidAsync("startComment", isHtml, CultureInfo.CurrentUICulture.Name);
    }

    public async Task<string> ReadAsync() =>
        await (_module ?? throw new InvalidOperationException("The comment editor is not started.")).InvokeAsync<string?>("readComment") ?? string.Empty;

    public async Task StopAsync()
    {
        if (_module is not null)
        {
            await _module.InvokeVoidAsync("stopComment");
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_module is not null)
        {
            await _module.DisposeAsync();
            _module = null;
        }
    }
}

/// <summary>The tag picker's suggestions, asked by the script (<c>ticket-tags.js</c>) of the API's tag list, as the original's picker asks its own.</summary>
public sealed class TagSuggestions(ITicketsServiceDelegate tickets)
{
    [JSInvokable]
    public async Task<TagSuggestionDto[]> SuggestTagsAsync(string term) =>
        (await tickets.GetTagListAsync(term, CancellationToken.None)).Value ?? [];
}
