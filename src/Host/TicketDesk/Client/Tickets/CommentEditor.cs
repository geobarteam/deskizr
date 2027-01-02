using System.Globalization;
using Deskizr.Host.TicketDesk.Client.Shared.Design;
using Microsoft.JSInterop;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>The comment editor's script, the module of the new ticket form's editors (<c>wwwroot/js/ticket-editor.js</c>).</summary>
public sealed class CommentEditor(IJSRuntime js) : ICommentEditor, IAsyncDisposable, IDisposable
{
    /// <summary>A container disposed synchronously holds no module to release: the browser's runtime keeps none past the page.</summary>
    public void Dispose() => _module = null;

    private IJSObjectReference? _module;

    public async Task StartAsync(bool isHtml)
    {
        _module ??= await js.InvokeAsync<IJSObjectReference>("import", "./js/ticket-editor.js");
        await _module.InvokeVoidAsync("startComment", isHtml, CultureInfo.CurrentUICulture.Name, TextEditor.CommentId);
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
