namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>
/// An activity's comment editor in the browser (roadmap item P-012, DEV-27): the original's <c>editTicket.configureCommentEditor</c>
/// (<c>Scripts/ticketdesk/edit-ticket.js:100-160</c>) kept through JavaScript interop: summernote or the Markdown editor on the
/// element the form's <c>TextEditor</c> gives the comment.
/// </summary>
public interface ICommentEditor
{
    /// <summary>Starts the editor on the form's comment: summernote when <paramref name="isHtml"/>, the Markdown editor otherwise.</summary>
    Task StartAsync(bool isHtml);

    /// <summary>The comment as the editor holds it, empty when it holds nothing.</summary>
    Task<string> ReadAsync();

    /// <summary>Takes the editor off the form, which the page then removes.</summary>
    Task StopAsync();
}
