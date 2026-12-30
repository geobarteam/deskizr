using Deskizr.Application.Tickets.Domain;

namespace Deskizr.Application.Tickets.Infrastructure;

/// <summary>
/// The file store on the file system, as the original's without Azure settings (<c>TicketDeskFileStore</c>,
/// <c>TicketDeskFileStorage.cs:39, 47-142</c>): a ticket's files in <c>ticketdesk-attachments/&lt;ticket id&gt;</c> under the store's folder,
/// listed by name; a form's pending files in <c>ticketdesk-attachments/pending</c>, each named <c>&lt;name&gt;.&lt;temporary id&gt;</c>, so an
/// existing store of the original is read as it stands.
/// </summary>
public sealed class AttachmentStoreGateway(FileStoreSetting setting) : IAttachmentStoreGateway
{
    public IReadOnlyList<string> ListAttachments(int ticketId) => [.. ListAttachmentSizes(ticketId).Select(file => file.Name)];

    public IReadOnlyList<(string Name, long Size)> ListAttachmentSizes(int ticketId)
    {
        var folder = TicketFolder(ticketId);
        return Directory.Exists(folder)
            ? [.. new DirectoryInfo(folder).EnumerateFiles().OrderBy(file => file.Name, StringComparer.OrdinalIgnoreCase).Select(file => (file.Name, file.Length))]
            : [];
    }

    public Stream? OpenAttachment(int ticketId, string fileName)
    {
        var path = Path.Combine(TicketFolder(ticketId), fileName);
        return File.Exists(path) ? File.OpenRead(path) : null;
    }

    public async Task SavePendingAsync(Guid tempId, string fileName, byte[] content, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(PendingFolder);
        await File.WriteAllBytesAsync(PendingPath(tempId, fileName), content, cancellationToken);
    }

    public void DeletePending(Guid tempId, string fileName) => File.Delete(PendingPath(tempId, fileName));

    public void DeleteAttachment(int ticketId, string fileName) => File.Delete(Path.Combine(TicketFolder(ticketId), fileName));

    public IReadOnlyList<string> CommitPending(Guid tempId, int ticketId)
    {
        var suffix = "." + tempId.ToString();
        var pending = Directory.Exists(PendingFolder)
            ? Directory.EnumerateFiles(PendingFolder, "*" + suffix).Select(file => Path.GetFileName(file)[..^suffix.Length]).Order(StringComparer.OrdinalIgnoreCase).ToList()
            : [];
        var folder = TicketFolder(ticketId);
        foreach (var name in pending)
        {
            Directory.CreateDirectory(folder);
            var target = TicketAttachments.FreeName(name, candidate => File.Exists(Path.Combine(folder, candidate)));
            File.Move(PendingPath(tempId, name), Path.Combine(folder, target));
        }

        return pending;
    }

    private string Root => Path.Combine(setting.Path, "ticketdesk-attachments");

    private string PendingFolder => Path.Combine(Root, "pending");

    private string TicketFolder(int ticketId) => Path.Combine(Root, ticketId.ToString(System.Globalization.CultureInfo.InvariantCulture));

    private string PendingPath(Guid tempId, string fileName) => Path.Combine(PendingFolder, $"{fileName}.{tempId}");
}
