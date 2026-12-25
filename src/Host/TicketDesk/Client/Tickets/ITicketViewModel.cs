using Deskizr.Contracts.Tickets;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>
/// A ticket's page (roadmap item P-010; the original's <c>TicketController.Index</c> and <c>Scripts/ticketdesk/edit-ticket.js</c>): the
/// ticket, or the ticket center for no ticket or one that does not exist, and the watch button. A failure of the API shows the error
/// page, as the original's failing action does.
/// </summary>
public interface ITicketViewModel
{
    /// <summary>The ticket shown, or null before it came.</summary>
    TicketDto? Ticket { get; }

    /// <summary>The ticket of the address; none, or one that does not exist, goes to the ticket center (<c>TicketController.cs:42-55</c>).</summary>
    Task LoadAsync(int? ticketId, CancellationToken cancellationToken);

    /// <summary>The watch button: the subscription changed, then the ticket shown again (<c>edit-ticket.js:162-174</c>).</summary>
    Task ChangeSubscriptionAsync(CancellationToken cancellationToken);

    /// <summary>The form of the activity opened under the buttons (roadmap item P-012), or null.</summary>
    TicketActivityFormDto? ActivityForm { get; }

    /// <summary>The values of the open form: the user and the priority chosen, the status box.</summary>
    TicketActivityInput ActivityInput { get; }

    /// <summary>The comment's message when the form asks for one it has not got, or null.</summary>
    string? CommentError { get; }

    /// <summary>An activity's button: its form from the API, under the buttons (<c>editTicket.loadActivity</c>).</summary>
    Task OpenActivityAsync(string activity, CancellationToken cancellationToken);

    /// <summary>Edit's values (roadmap item P-013) that the page binds: the lists and text boxes the editors' scripts do not take over.</summary>
    TicketEditInput EditInput { get; }

    /// <summary>The messages of a refused Edit, each with its field (only those of a field are shown, as the original's form shows them).</summary>
    IReadOnlyList<KeyValuePair<string, string>> EditErrors { get; }

    /// <summary>Starts the comment's editor once the form is on the page, once per form, and for Edit the details' editor, the tag picker and the date pickers.</summary>
    Task StartCommentEditorAsync();

    /// <summary>Cancel: the form closed, nothing sent (<c>editTicket.cancelActivity</c>).</summary>
    Task CancelActivityAsync();

    /// <summary>
    /// The form's button: a comment the activity requires asked for, as the original's form checks it; otherwise the activity posted, and
    /// on success the form closed and the ticket shown again (<c>editTicket.completeActivity</c>). Refused, the form stays, as the original
    /// shows it again. Edit Attachments sends its upload area's temporary id and the attached files removed (roadmap item P-015).
    /// </summary>
    Task SubmitActivityAsync(CancellationToken cancellationToken);

    /// <summary>Where a file of the ticket downloads from (roadmap item P-015): the API, with the session.</summary>
    string FileAddress(string fileName);
}
