using System.Globalization;
using Deskizr.Host.TicketDesk.Client.Shared.Design;
using Microsoft.JSInterop;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>
/// The editors' script as a module of the page's life: started with the editor of the settings, the tag picker of Edit when its form shows tags, the date pickers of Edit,
/// the visitor's culture (summernote's and the picker's texts), and the tag suggestions; read when the form is sent; stopped when the page
/// goes.
/// </summary>
public sealed class TicketEditor(IJSRuntime js, ITicketsServiceDelegate tickets) : ITicketEditor, IAsyncDisposable, IDisposable
{
    private IJSObjectReference? _module;

    private DotNetObjectReference<TagSuggestions>? _suggestions;

    public async Task StartAsync(bool isHtml, bool allowTags, bool hasDates)
    {
        _module ??= await js.InvokeAsync<IJSObjectReference>("import", "./js/ticket-editor.js");
        _suggestions ??= DotNetObjectReference.Create(new TagSuggestions(tickets));
        await _module.InvokeVoidAsync("start", isHtml, allowTags, CultureInfo.CurrentUICulture.Name, _suggestions, hasDates, TextEditor.DetailsId);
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
