using Deskizr.Contracts.Tickets;
using Microsoft.AspNetCore.Components.Forms;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>
/// The new ticket page (roadmap item P-011; the original's <c>TicketController.New</c> and <c>Views/Ticket/New.cshtml</c>): the form the
/// API gives, the editors started on it, and Create: the editor's details taken in, the form's own checks, then the API's; the ticket's page
/// after it is created, the messages at their fields when it is refused. A failure of the API shows the error page.
/// </summary>
public interface INewTicketViewModel
{
    /// <summary>The form, or null before it came.</summary>
    NewTicketFormDto? Form { get; }

    NewTicket Model { get; }

    /// <summary>The ticket's tags, in the order they are sent in.</summary>
    IReadOnlyList<string> Tags { get; set; }

    /// <summary>The API's messages of the whole form.</summary>
    IReadOnlyList<string> Errors { get; }

    /// <summary>A new visit of the page: the form of the API, the fields it does not show left empty.</summary>
    Task LoadAsync(CancellationToken cancellationToken);

    /// <summary>Starts the editors once the form is on the page, once per visit.</summary>
    Task StartEditorsAsync();

    /// <summary>
    /// The text of a date, typed or picked, by the name of its field: a date is written as the calendar writes it;
    /// another text stays as typed and is refused at its field (DEV-61).
    /// </summary>
    void SetDate(EditContext context, string field, string? text);

    /// <summary>The names of the tags that start with <paramref name="term"/>, as the API lists them; none when it fails.</summary>
    Task<IReadOnlyList<string>> SuggestTagsAsync(string term);

    /// <summary>Takes the editors off the page when it goes.</summary>
    Task StopEditorsAsync();

    /// <summary>
    /// Create: the editor's details and the tags taken into the form, the form's checks (the original's client validation), and only then the API; the
    /// API's messages go to their fields.
    /// </summary>
    Task SubmitAsync(EditContext context, CancellationToken cancellationToken);
}
