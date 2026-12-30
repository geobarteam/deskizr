namespace Deskizr.Contracts.Tickets;

/// <summary>A file attached to a ticket, by name and size in bytes.</summary>
public sealed record AttachmentFileDto(string Name, long Size);
