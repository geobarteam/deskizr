using System.Globalization;
using Deskizr.Host.TicketDesk.Client.Shared.Design;
using Microsoft.JSInterop;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>
/// The editors' script as a module of the page's life: started with the editor of the settings or of the ticket and the visitor's culture
/// (summernote's texts); read when the form is sent; stopped when the page goes.
/// </summary>
public sealed class TicketEditor(IJSRuntime js) : ITicketEditor, IAsyncDisposable
{
    private IJSObjectReference? _module;

    public async Task StartAsync(bool isHtml)
    {
        _module ??= await js.InvokeAsync<IJSObjectReference>("import", "./js/ticket-editor.js");
        await _module.InvokeVoidAsync("start", isHtml, CultureInfo.CurrentUICulture.Name, TextEditor.DetailsId);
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
    }
}
