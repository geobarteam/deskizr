namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>
/// The ticket forms' editors in the browser (roadmap item P-011, DEV-27): the original's scripts kept through JavaScript interop
/// (<c>wwwroot/js/ticket-editor.js</c>): summernote or the Markdown editor on the element the form's <c>TextEditor</c> gives the details, and, on Edit only, the tag picker and the date pickers.
/// </summary>
public interface ITicketEditor
{
    /// <summary>
    /// Starts the editors on the form's elements: summernote when <paramref name="isHtml"/>, the tag picker when <paramref name="allowTags"/>, the
    /// date pickers when <paramref name="hasDates"/>: the new ticket's form holds its tags and dates itself, Edit's until slice 13b of spec DesignSystem not.
    /// </summary>
    Task StartAsync(bool isHtml, bool allowTags, bool hasDates);

    /// <summary>The editors' values; no tags and no dates when the form holds them itself.</summary>
    Task<TicketEditorValues> ReadAsync();

    /// <summary>Takes the editors off the page's elements, when the page goes (a scoped service lives as long as the client in the browser).</summary>
    Task StopAsync();
}
