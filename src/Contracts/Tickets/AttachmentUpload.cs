namespace Deskizr.Contracts.Tickets;

/// <summary>
/// A file uploaded to a form (roadmap item P-015; the original's dropzone post to <c>/file/upload</c>): the form's temporary id, the file's
/// name and its bytes, sent as JSON (DEV-7).
/// </summary>
public sealed record AttachmentUpload(Guid TempId, string FileName, byte[] Content);
