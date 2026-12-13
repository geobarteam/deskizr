using Deskizr.Contracts.Tickets;
using Microsoft.AspNetCore.Components;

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

    /// <summary>Starts the comment's editor once the form is on the page, once per form.</summary>
    Task StartCommentEditorAsync();

    /// <summary>Cancel: the form closed, nothing sent (<c>editTicket.cancelActivity</c>).</summary>
    Task CancelActivityAsync();

    /// <summary>
    /// The form's button: a comment the activity requires asked for, as the original's form checks it; otherwise the activity posted, and
    /// on success the form closed and the ticket shown again (<c>editTicket.completeActivity</c>). Refused, the form stays, as the original
    /// shows it again.
    /// </summary>
    Task SubmitActivityAsync(CancellationToken cancellationToken);
}

/// <summary>What the activity form's fields hold.</summary>
public sealed class TicketActivityInput
{
    public string? AssignedTo { get; set; }

    public string? Priority { get; set; }

    /// <summary>The box of Provide Info (Reactivate Ticket) or of Re-open (Assign to me?).</summary>
    public bool Checked { get; set; }
}

public sealed class TicketViewModel(ITicketServiceDelegate tickets, NavigationManager navigation, ICommentEditor commentEditor) : ITicketViewModel
{
    private bool commentEditorStarted;

    public TicketDto? Ticket { get; private set; }

    public TicketActivityFormDto? ActivityForm { get; private set; }

    public TicketActivityInput ActivityInput { get; private set; } = new();

    public string? CommentError { get; private set; }

    public async Task OpenActivityAsync(string activity, CancellationToken cancellationToken)
    {
        await CloseActivityAsync();
        var form = Value(await tickets.GetActivityFormAsync(Ticket!.TicketId, activity, cancellationToken));
        ActivityInput = new TicketActivityInput
        {
            AssignedTo = form.AssignedUsers?.FirstOrDefault()?.Id,
            Priority = form.Priorities is null ? null : form.Priority ?? string.Empty,
            Checked = form.Activity == "SupplyMoreInfo",
        };
        CommentError = null;
        ActivityForm = form;
    }

    public async Task StartCommentEditorAsync()
    {
        if (ActivityForm is { } form && !commentEditorStarted)
        {
            commentEditorStarted = true;
            await commentEditor.StartAsync(form.IsHtml);
        }
    }

    public Task CancelActivityAsync() => CloseActivityAsync();

    public async Task SubmitActivityAsync(CancellationToken cancellationToken)
    {
        var form = ActivityForm!;
        var comment = await commentEditor.ReadAsync();
        if (form.CommentRequired && comment.Length == 0)
        {
            CommentError = Deskizr.Contracts.Localization.Controllers.Strings.RequiredField;
            return;
        }

        CommentError = null;
        var values = new TicketActivityValues(comment, ActivityInput.AssignedTo, ActivityInput.Priority, form.Activity == "SupplyMoreInfo" && ActivityInput.Checked);
        if (!Value(await tickets.PerformActivityAsync(Ticket!.TicketId, form.Activity, values, cancellationToken)))
        {
            return;
        }

        await CloseActivityAsync();
        Ticket = Value(await tickets.GetTicketAsync(Ticket.TicketId, cancellationToken)) ?? Ticket;
    }

    private async Task CloseActivityAsync()
    {
        if (commentEditorStarted)
        {
            commentEditorStarted = false;
            await commentEditor.StopAsync();
        }

        ActivityForm = null;
        CommentError = null;
    }

    public async Task LoadAsync(int? ticketId, CancellationToken cancellationToken)
    {
        await CloseActivityAsync();
        Ticket = null;
        if (ticketId is not { } id)
        {
            navigation.NavigateTo("/tickets");
            return;
        }

        Ticket = Value(await tickets.GetTicketAsync(id, cancellationToken));
        if (Ticket is null)
        {
            navigation.NavigateTo("/tickets");
        }
    }

    public async Task ChangeSubscriptionAsync(CancellationToken cancellationToken)
    {
        var id = Ticket!.TicketId;
        Value(await tickets.ChangeSubscriptionAsync(id, cancellationToken));
        Ticket = Value(await tickets.GetTicketAsync(id, cancellationToken)) ?? Ticket;
    }

    /// <summary>
    /// A line of the details' header whose resource holds markup (<c>_TicketDetails.cshtml:181-191</c>, written with <c>Html.Raw</c>): the
    /// resource's markup kept, each value encoded. The original's request validation refuses markup in a display name, so every name it
    /// accepts shows the same.
    /// </summary>
    public static MarkupString Line(string resource, params string?[] values) =>
        new(string.Format(System.Globalization.CultureInfo.CurrentCulture, resource, [.. values.Select(value => System.Net.WebUtility.HtmlEncode(value ?? string.Empty))]));

    /// <summary>The assigned user's line: the user's name, or the warning label Unassigned (<c>_TicketDetails.cshtml:184</c>).</summary>
    public static MarkupString AssignedLine(string resource, string unassigned, string? assignedToName) =>
        assignedToName is null
            ? new(string.Format(System.Globalization.CultureInfo.CurrentCulture, resource, $"<span class='label label-warning'>{System.Net.WebUtility.HtmlEncode(unassigned)}</span>"))
            : Line(resource, assignedToName);

    /// <summary>A date and time as the original shows them: the short date, a space, the short time, on the stored clock.</summary>
    public static string DateAndTime(DateTimeOffset value) =>
        $"{value.DateTime.ToString("d", System.Globalization.CultureInfo.CurrentCulture)} {value.DateTime.ToString("t", System.Globalization.CultureInfo.CurrentCulture)}";

    private static T Value<T>(Shared.Services.ServiceResult<T> result) =>
        result.Error is null ? result.Value! : throw new InvalidOperationException(result.Error);
}
