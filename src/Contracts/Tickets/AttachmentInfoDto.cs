namespace Deskizr.Contracts.Tickets;

/// <summary>
/// A file of the attachment info (<c>FileController.GetAttachmentsInfo</c>): its name, its size in bytes, attached (true) or pending, its
/// content type by its extension, and the address it downloads from.
/// </summary>
public sealed record AttachmentInfoDto(string Name, long Size, bool IsAttached, string Type, string Url);
