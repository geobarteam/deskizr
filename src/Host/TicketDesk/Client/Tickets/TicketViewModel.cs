using Deskizr.Contracts.Tickets;
using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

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

    /// <summary>The start of the open form's editors, done once they can be read.</summary>
    private Task _editorsStart = Task.CompletedTask;

    /// <summary>The form that is sent as soon as its editors can be read.</summary>
    private TicketActivityFormDto? _waiting;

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
            _editorsStart = StartAsync(form);
            await _editorsStart;
        }
    }

    private async Task StartAsync(TicketActivityFormDto form)
    {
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

    /// <summary>
    /// Waits until the form's editors can be read: the form stands before their scripts do, and a form sent then would otherwise fail and
    /// take what was typed with it. False when it is not to be sent: it waits already, or it was closed meanwhile.
    /// </summary>
    private async Task<bool> EditorsReadyAsync(TicketActivityFormDto form)
    {
        if (ReferenceEquals(_waiting, form))
        {
            return false;
        }

        _waiting = form;
        await _editorsStart;
        var goesOn = ReferenceEquals(_waiting, form);
        _waiting = goesOn ? null : _waiting;
        return goesOn;
    }

    public Task CancelActivityAsync() => CloseActivityAsync();

    public async Task SubmitActivityAsync(CancellationToken cancellationToken)
    {
        var form = ActivityForm!;
        if (!await EditorsReadyAsync(form))
        {
            return;
        }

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
        _waiting = null;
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
