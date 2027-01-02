using Deskizr.Contracts.Tickets;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

public sealed class AttachmentUploader(IAttachmentServiceDelegate files) : IAttachmentUploader
{
    /// <summary>The longest request the API reads, ASP.NET Core's own limit: a file longer than this can never arrive, so it is not read into the browser's memory.</summary>
    private const long LongestRequest = 30_000_000;

    /// <summary>The longest side of an image's picture, in pixels.</summary>
    private const int PictureSide = 120;

    private const string PictureType = "image/png";

    /// <summary>How long a picture is waited for: the browser never answers for an image it cannot draw.</summary>
    private static readonly TimeSpan s_pictureWait = TimeSpan.FromSeconds(5);

    private readonly List<string> _removed = [];

    private List<UploadFile> _files = [];

    private Guid _tempId;

    public event Action? Changed;

    public IReadOnlyList<UploadFile> Files => _files;

    public string Removed => string.Join(',', _removed);

    public async Task StartAsync(Guid tempId, int? ticketId)
    {
        Stop();
        _tempId = tempId;
        if (ticketId is { } id)
        {
            var attached = (await files.GetAttachmentsInfoAsync(id, CancellationToken.None)).Value ?? [];
            _files = [.. attached.Select(file => new UploadFile(file.Name, file.Size, UploadFileState.Attached) { Picture = IsImage(file.Type) ? file.Url : null })];
            Changed?.Invoke();
        }
    }

    public async Task AddAsync(IBrowserFile file)
    {
        ArgumentNullException.ThrowIfNull(file);
        var shown = new UploadFile(file.Name, file.Size, UploadFileState.Sending);
        _files.Add(shown);
        Changed?.Invoke();

        shown.State = await SendAsync(_tempId, file) ? UploadFileState.Sent : UploadFileState.Failed;
        Changed?.Invoke();

        if (shown.State == UploadFileState.Sent && IsImage(file.ContentType))
        {
            shown.Picture = await PictureAsync(file);
            Changed?.Invoke();
        }
    }

    public async Task RemoveAsync(UploadFile file)
    {
        ArgumentNullException.ThrowIfNull(file);
        if (file.State == UploadFileState.Attached)
        {
            _removed.Add(file.Name);
        }
        else
        {
            // A failed file is asked for too: the API may have it, though its answer never came.
            var deleted = (await files.DeleteAsync(new DeletePendingAttachment(_tempId, file.Name), CancellationToken.None)).Value;
            if (!deleted && file.State != UploadFileState.Failed)
            {
                return;
            }
        }

        _files.Remove(file);
        Changed?.Invoke();
    }

    public void Stop()
    {
        // A new list: a file still on its way belongs to the form that went.
        _files = [];
        _removed.Clear();
    }

    private static bool IsImage(string type) => type.StartsWith("image/", StringComparison.Ordinal);

    private async Task<bool> SendAsync(Guid tempId, IBrowserFile file) =>
        file.Size <= LongestRequest
        && await ReadAsync(file) is { } content
        && (await files.UploadAsync(new AttachmentUpload(tempId, file.Name, content), CancellationToken.None)).Value;

    /// <summary>The file's bytes; null when the browser cannot read it, such as a file deleted after it was chosen.</summary>
    private static async Task<byte[]?> ReadAsync(IBrowserFile file)
    {
        try
        {
            await using var stream = file.OpenReadStream(LongestRequest);
            using var content = new MemoryStream();
            await stream.CopyToAsync(content);
            return content.ToArray();
        }
        catch (Exception exception) when (exception is JSException or IOException)
        {
            return null;
        }
    }

    /// <summary>A small picture of the image, drawn by the browser; null when it cannot draw it.</summary>
    private static async Task<string?> PictureAsync(IBrowserFile file)
    {
        try
        {
            var picture = await file.RequestImageFileAsync(PictureType, PictureSide, PictureSide).AsTask().WaitAsync(s_pictureWait);
            return await ReadAsync(picture) is { } content ? $"data:{PictureType};base64,{Convert.ToBase64String(content)}" : null;
        }
        catch (Exception exception) when (exception is JSException or TimeoutException)
        {
            return null;
        }
    }
}
