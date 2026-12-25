namespace Deskizr.Contracts.Tickets;

/// <summary>The API's own command: an upload by a ticket user, stored as a pending file, or ignored in demo mode.</summary>
public sealed record UploadPendingAttachment(AttachmentUpload Upload, bool DemoMode);
