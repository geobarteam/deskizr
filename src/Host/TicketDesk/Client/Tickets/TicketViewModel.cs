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

/// <summary>What the activity form's fields hold.</summary>
public sealed class TicketActivityInput
{
    public string? AssignedTo { get; set; }

    public string? Priority { get; set; }

    /// <summary>The box of Provide Info (Reactivate Ticket) or of Re-open (Assign to me?).</summary>
    public bool Checked { get; set; }
}

/// <summary>What Edit's bound fields hold (roadmap item P-013): the project, the title, the lists, the durations as typed and the owner.</summary>
public sealed class TicketEditInput
{
    public int ProjectId { get; set; }

    public string? Title { get; set; }

    public string? TicketType { get; set; }

    public string? Category { get; set; }

    public string? Priority { get; set; }

    public string? EstimatedDuration { get; set; }

    public string? ActualDuration { get; set; }

    public string? Owner { get; set; }
}

public sealed class TicketViewModel(
    ITicketServiceDelegate tickets,
    NavigationManager navigation,
    ICommentEditor commentEditor,
    ITicketEditor ticketEditor,
    IAttachmentUploader uploader,
    IAttachmentServiceDelegate files) : ITicketViewModel
{
    private bool _commentEditorStarted;

    private bool _ticketEditorStarted;

    /// <summary>The temporary id of Edit Attachments' upload area, out of demo mode (<c>_ModifyAttachments.cshtml</c>'s hidden <c>tempId</c>).</summary>
    private Guid? _attachmentsTempId;

    private bool _uploaderStarted;

    private bool _closing;

    public TicketDto? Ticket { get; private set; }

    public TicketActivityFormDto? ActivityForm { get; private set; }

    public TicketActivityInput ActivityInput { get; private set; } = new();

    public TicketEditInput EditInput { get; private set; } = new();

    public IReadOnlyList<KeyValuePair<string, string>> EditErrors { get; private set; } = [];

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
        if (form.Edit is { } edit)
        {
            EditInput = new TicketEditInput
            {
                ProjectId = edit.ProjectId,
                Title = edit.Title,
                TicketType = edit.TicketType,
                Category = edit.Category,
                Priority = edit.Priorities is null ? null : edit.Priority ?? string.Empty,
                EstimatedDuration = edit.EstimatedDuration,
                ActualDuration = edit.ActualDuration,
                Owner = edit.Owners is null ? null : edit.Owner,
            };
        }

        _attachmentsTempId = form.Activity == "ModifyAttachments" && !form.DemoMode ? Guid.NewGuid() : null;
        CommentError = null;
        ActivityForm = form;
    }

    public string FileAddress(string fileName) => files.FileAddress(Ticket!.TicketId, fileName);

    public async Task StartCommentEditorAsync()
    {
        if (ActivityForm is { } form && !_commentEditorStarted && !_closing)
        {
            _commentEditorStarted = true;
            if (form.Edit is { } edit)
            {
                _ticketEditorStarted = true;
                await ticketEditor.StartAsync(edit.IsHtml, edit.Tags is not null);
            }

            await commentEditor.StartAsync(form.IsHtml);
            if (_attachmentsTempId is { } tempId)
            {
                _uploaderStarted = true;
                await uploader.StartAsync(tempId, Ticket!.TicketId);
            }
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
        if (form.Edit is { } edit)
        {
            await SubmitEditAsync(edit, comment, cancellationToken);
            return;
        }

        var removed = _uploaderStarted ? await uploader.ReadRemovedAsync() : string.Empty;
        var values = new TicketActivityValues(
            comment,
            ActivityInput.AssignedTo,
            ActivityInput.Priority,
            form.Activity == "SupplyMoreInfo" && ActivityInput.Checked,
            null,
            _attachmentsTempId,
            removed.Length == 0 ? null : removed);
        if (!Value(await tickets.PerformActivityAsync(Ticket!.TicketId, form.Activity, values, cancellationToken)))
        {
            return;
        }

        await CloseActivityAsync();
        Ticket = Value(await tickets.GetTicketAsync(Ticket.TicketId, cancellationToken)) ?? Ticket;
    }

    /// <summary>
    /// Edit's post (<c>_EditTicketInfo.cshtml</c>'s fields as the original's form posts them): the bound fields and what the editors hold,
    /// the tags only when the form shows them; refused, the form stays with the messages of its fields.
    /// </summary>
    private async Task SubmitEditAsync(TicketEditFormDto edit, string comment, CancellationToken cancellationToken)
    {
        var editors = await ticketEditor.ReadAsync();
        var values = new TicketEditValues(
            EditInput.ProjectId,
            EditInput.Title,
            EditInput.TicketType,
            EditInput.Category,
            EditInput.Priority,
            edit.Tags is null ? null : editors.TagList,
            editors.DueDate,
            editors.TargetDate,
            editors.ResolutionDate,
            EditInput.EstimatedDuration,
            EditInput.ActualDuration,
            editors.Details,
            EditInput.Owner);
        var result = await tickets.EditTicketAsync(Ticket!.TicketId, new TicketActivityValues(comment, null, null, false, values), cancellationToken);
        EditErrors = result.Errors;
        if (!result.Value)
        {
            return;
        }

        await CloseActivityAsync();
        Ticket = Value(await tickets.GetTicketAsync(Ticket.TicketId, cancellationToken)) ?? Ticket;
    }

    /// <summary>
    /// The editors stopped while their elements are still on the page, then the form closed. A render while an editor stops (each stop
    /// awaits the browser) still shows the form: <c>closing</c> keeps the page from starting its editors again on it.
    /// </summary>
    private async Task CloseActivityAsync()
    {
        _closing = true;
        if (_commentEditorStarted)
        {
            _commentEditorStarted = false;
            await commentEditor.StopAsync();
        }

        if (_ticketEditorStarted)
        {
            _ticketEditorStarted = false;
            await ticketEditor.StopAsync();
        }

        if (_uploaderStarted)
        {
            _uploaderStarted = false;
            await uploader.StopAsync();
        }

        _attachmentsTempId = null;
        ActivityForm = null;
        CommentError = null;
        EditErrors = [];
        _closing = false;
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
