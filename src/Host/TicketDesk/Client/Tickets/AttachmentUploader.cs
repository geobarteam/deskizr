using Microsoft.JSInterop;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>The upload area's script as a module of the page's life.</summary>
public sealed class AttachmentUploader(IJSRuntime js, IAttachmentServiceDelegate files) : IAttachmentUploader, IAsyncDisposable, IDisposable
{
    /// <summary>The original's default thumbnail for a file that is no image (<c>Views/Ticket/New.cshtml:47</c>).</summary>
    private const string DefaultThumbnail = "content/images/general-file.png";

    /// <summary>The guard's message for a read before the area started, pinned by <c>AttachmentUploaderTests</c>.</summary>
    private const string NotStarted = "The upload area is not started.";

    private IJSObjectReference? _module;

    private DotNetObjectReference<AttachmentUploads>? _uploads;

    public async Task StartAsync(Guid tempId, int? ticketId)
    {
        var attached = ticketId is { } id ? (await files.GetAttachmentsInfoAsync(id, CancellationToken.None)).Value ?? [] : [];
        _module ??= await js.InvokeAsync<IJSObjectReference>("import", "./js/ticket-file-uploader.js");
        _uploads?.Dispose();
        _uploads = DotNetObjectReference.Create(new AttachmentUploads(files, tempId));
        await _module.InvokeVoidAsync("start", _uploads, attached, DefaultThumbnail);
    }

    public async Task<string> ReadRemovedAsync()
    {
        if (_module is null)
        {
            throw new InvalidOperationException(NotStarted);
        }

        return await _module.InvokeAsync<string?>("removed") ?? string.Empty;
    }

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
            await _module.DisposeAsync();
            _module = null;
        }

        Dispose();
    }

    public void Dispose()
    {
        _uploads?.Dispose();
        _uploads = null;
    }
}
