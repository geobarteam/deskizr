namespace Deskizr.Contracts.Tickets;

/// <summary>A pending file removed from a form (the original's <c>/file/delete</c>): the form's temporary id and the file's name.</summary>
public sealed record DeletePendingAttachment(Guid TempId, string FileName);
