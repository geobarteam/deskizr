namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>A file of an upload area: what the user is shown of it.</summary>
public sealed class UploadFile(string name, long size, UploadFileState state)
{
    public string Name { get; } = name;

    /// <summary>In bytes.</summary>
    public long Size { get; } = size;

    public UploadFileState State { get; set; } = state;

    /// <summary>The address of an image's picture; null for a file that is no image, or none that can be shown.</summary>
    public string? Picture { get; set; }
}
