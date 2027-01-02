namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>
/// The editor of a ticket's details in the browser (roadmap item P-011, DEV-27): the original's scripts kept through JavaScript interop
/// (<c>wwwroot/js/ticket-editor.js</c>): summernote or the Markdown editor on the element the form's <c>TextEditor</c> gives the details, on a new ticket and on Edit.
/// </summary>
public interface ITicketEditor
{
    /// <summary>Starts the editor on the form's element: summernote when <paramref name="isHtml"/>, otherwise the Markdown editor.</summary>
    Task StartAsync(bool isHtml);

    /// <summary>What the editor holds.</summary>
    Task<TicketEditorValues> ReadAsync();

    /// <summary>Takes the editor off the page's element, when the page goes (a scoped service lives as long as the client in the browser).</summary>
    Task StopAsync();
}
