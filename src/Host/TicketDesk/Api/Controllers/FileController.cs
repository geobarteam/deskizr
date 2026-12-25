using Deskizr.Application.Tickets.Handlers.DeletePendingAttachment;
using Deskizr.Application.Tickets.Handlers.UploadPendingAttachment;
using Deskizr.Application.Tickets.Queries.GetAttachedFile;
using Deskizr.Application.Tickets.Queries.GetAttachmentsInfo;
using Deskizr.Contracts.Tickets;
using Deskizr.Contracts.Users;
using Deskizr.Host.TicketDesk.Api.Hosting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.Options;

namespace Deskizr.Host.TicketDesk.Api.Controllers;

/// <summary>
/// The attachments (roadmap item P-015; the original's <c>FileController</c> under <c>TdAuthorize</c> for the ticket users): the upload and the
/// removal of a form's pending file as JSON requests (DEV-7), the attachment info and the download, called with the session (DEV-27). Every
/// file name is a plain one (DEV-35).
/// </summary>
[ApiController]
[Authorize(Policy = TicketDeskPolicies.TicketUsers)]
[Route("api/file")]
public sealed class FileController(IOptions<TicketDeskOptions> options) : ControllerBase
{
    private static readonly FileExtensionContentTypeProvider s_contentTypes = new();

    /// <summary>Dropzone reads a message from the answer, as the original's <c>{ message: "" }</c>.</summary>
    private static readonly object s_dropzoneAnswer = new { Message = string.Empty };

    /// <summary>The file stored as pending under the form's temporary id; answered, and nothing stored, in demo mode.</summary>
    [HttpPost("upload")]
    public async Task<IActionResult> Upload([FromBody] AttachmentUpload upload, [FromServices] IUploadPendingAttachmentHandler handler, CancellationToken cancellationToken) =>
        (await handler.Handle(new UploadPendingAttachment(upload, options.Value.DemoModeEnabled), cancellationToken))
            .ToActionResult(this, _ => Ok(s_dropzoneAnswer));

    [HttpPost("delete")]
    public async Task<IActionResult> Delete([FromBody] DeletePendingAttachment removal, [FromServices] IDeletePendingAttachmentHandler handler, CancellationToken cancellationToken) =>
        (await handler.Handle(removal, cancellationToken)).ToActionResult(this, _ => Ok(s_dropzoneAnswer));

    /// <summary>The ticket's files, each with its content type by its extension and its download address.</summary>
    [HttpGet("get-attachments-info")]
    public async Task<IActionResult> GetAttachmentsInfo(int id, [FromServices] IGetAttachmentsInfoQuery query, CancellationToken cancellationToken) =>
        (await query.Execute(new GetAttachmentsInfo(id), cancellationToken)).ToActionResult(this, files => Ok(files.Select(file => new AttachmentInfoDto(
            file.Name,
            file.Size,
            true,
            s_contentTypes.TryGetContentType(file.Name, out var type) ? type : "application/octet-stream",
            $"/api/file/{id}/{Uri.EscapeDataString(file.Name)}"))));

    /// <summary>The file as bytes, never shown in the browser (<c>FileController.cs:107</c>): a download under its name (DEV-49).</summary>
    [HttpGet("{ticketId:int}/{fileName}")]
    public async Task<IActionResult> GetFile(int ticketId, string fileName, [FromServices] IGetAttachedFileQuery query, CancellationToken cancellationToken) =>
        (await query.Execute(new GetAttachedFile(ticketId, fileName), cancellationToken)).ToActionResult(this, file => File(file, "application/octet-stream", fileName));
}
