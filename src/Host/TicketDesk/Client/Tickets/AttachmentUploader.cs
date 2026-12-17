using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client.Shared.Services;
using Microsoft.JSInterop;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>The attachments' calls to the API (roadmap item P-015), each answering a result in place of an exception.</summary>
public interface IAttachmentServiceDelegate
{
    /// <summary>The file stored as pending under the form's temporary id: true; false, with the message, when the API refuses it.</summary>
    Task<ServiceResult<bool>> UploadAsync(AttachmentUpload upload, CancellationToken cancellationToken);

    /// <summary>The pending file removed: true; false, with the message, when the API refuses it.</summary>
    Task<ServiceResult<bool>> DeleteAsync(DeletePendingAttachment removal, CancellationToken cancellationToken);

    /// <summary>The files attached to the ticket, each address the API's own.</summary>
    Task<ServiceResult<AttachmentInfoDto[]>> GetAttachmentsInfoAsync(int ticketId, CancellationToken cancellationToken);

    /// <summary>Where a file attached to the ticket downloads from: the API, called with the session cookie (DEV-27).</summary>
    string FileAddress(int ticketId, string fileName);
}

public sealed class AttachmentServiceDelegate(IFileApi api, Uri apiAddress) : IAttachmentServiceDelegate
{
    public Task<ServiceResult<bool>> UploadAsync(AttachmentUpload upload, CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.UploadAsync(upload, cancellationToken));

    public Task<ServiceResult<bool>> DeleteAsync(DeletePendingAttachment removal, CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.DeleteAsync(removal, cancellationToken));

    public Task<ServiceResult<AttachmentInfoDto[]>> GetAttachmentsInfoAsync(int ticketId, CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(async () =>
            (await api.GetAttachmentsInfoAsync(ticketId, cancellationToken)).Select(file => file with { Url = new Uri(apiAddress, file.Url).AbsoluteUri }).ToArray());

    public string FileAddress(int ticketId, string fileName) =>
        new Uri(apiAddress, $"api/file/{ticketId}/{Uri.EscapeDataString(fileName)}").AbsoluteUri;
}

/// <summary>
/// What the upload area's script calls back (<c>wwwroot/js/ticket-file-uploader.js</c>): each file added sent to the API under the form's
/// temporary id, each pending file removed deleted there; false when the API refuses, so the area marks the file failed.
/// </summary>
public sealed class AttachmentUploads(IAttachmentServiceDelegate files, Guid tempId)
{
    [JSInvokable]
    public async Task<bool> UploadAsync(string fileName, byte[] content) =>
        (await files.UploadAsync(new AttachmentUpload(tempId, fileName, content), CancellationToken.None)).Value;

    [JSInvokable]
    public async Task<bool> DeleteAsync(string fileName) =>
        (await files.DeleteAsync(new DeletePendingAttachment(tempId, fileName), CancellationToken.None)).Value;
}

/// <summary>
/// A form's upload area in the browser (roadmap item P-015, DEV-27): the original's dropzone (<c>Scripts/ticketdesk/ticket-file-uploader.js</c>)
/// kept through JavaScript interop, uploading through the API with the session in place of its own post to <c>/file/upload</c>.
/// </summary>
public interface IAttachmentUploader
{
    /// <summary>Starts the area on the form's <c>#attachmentsDropZone</c>, its uploads under <paramref name="tempId"/>, showing the ticket's attached files when there is a ticket.</summary>
    Task StartAsync(Guid tempId, int? ticketId);

    /// <summary>The attached files the user removed, their names joined by commas, empty for none.</summary>
    Task<string> ReadRemovedAsync();

    /// <summary>Takes the area off the form, which the page then removes.</summary>
    Task StopAsync();
}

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
