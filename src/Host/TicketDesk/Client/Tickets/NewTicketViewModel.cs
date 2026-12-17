using Deskizr.Contracts.Tickets;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>
/// The new ticket page (roadmap item P-011; the original's <c>TicketController.New</c> and <c>Views/Ticket/New.cshtml</c>): the form the
/// API gives, the editors started on it, and Create: the editors' values taken in, the form's own checks, then the API's; the ticket's page
/// after it is created, the messages at their fields when it is refused. A failure of the API shows the error page.
/// </summary>
public interface INewTicketViewModel
{
    /// <summary>The form, or null before it came.</summary>
    NewTicketFormDto? Form { get; }

    NewTicket Model { get; }

    /// <summary>The API's messages of the whole form.</summary>
    IReadOnlyList<string> Errors { get; }

    /// <summary>A new visit of the page: the form of the API, the fields it does not show left empty.</summary>
    Task LoadAsync(CancellationToken cancellationToken);

    /// <summary>Starts the editors once the form is on the page, once per visit.</summary>
    Task StartEditorsAsync();

    /// <summary>Takes the editors off the page when it goes.</summary>
    Task StopEditorsAsync();

    /// <summary>
    /// Create: the editors' values taken into the form, the form's checks (the original's client validation), and only then the API; the
    /// API's messages go to their fields.
    /// </summary>
    Task SubmitAsync(EditContext context, CancellationToken cancellationToken);
}

public sealed class NewTicketViewModel(ITicketServiceDelegate tickets, ITicketEditor editor, NavigationManager navigation, IAttachmentUploader uploader) : INewTicketViewModel
{
    private bool _editorsStarted;

    private bool _uploaderStarted;

    private ValidationMessageStore? _messages;

    public NewTicketFormDto? Form { get; private set; }

    public NewTicket Model { get; private set; } = new();

    public IReadOnlyList<string> Errors { get; private set; } = [];

    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        var result = await tickets.GetNewTicketFormAsync(cancellationToken);
        var form = result.Error is null ? result.Value! : throw new InvalidOperationException(result.Error);
        Model = new NewTicket
        {
            ProjectId = form.ProjectId == 0 ? null : form.ProjectId,
            IsHtml = form.IsHtml,
            Owner = form.Owners is null ? null : form.Owner,
            AssignedTo = form.AssignedUsers is null ? null : string.Empty,
            // The form's hidden tempId (TicketController.cs:73, roadmap item P-015): the uploads go under it, none in demo mode.
            TempId = form.DemoMode ? null : Guid.NewGuid(),
        };
        Errors = [];
        _messages = null;
        _editorsStarted = false;
        _uploaderStarted = false;
        Form = form;
    }

    public async Task StartEditorsAsync()
    {
        if (Form is { } form && !_editorsStarted)
        {
            _editorsStarted = true;
            await editor.StartAsync(form.IsHtml, form.AllowEditTags);
            if (Model.TempId is { } tempId)
            {
                _uploaderStarted = true;
                await uploader.StartAsync(tempId, null);
            }
        }
    }

    public async Task StopEditorsAsync()
    {
        if (_editorsStarted)
        {
            await editor.StopAsync();
        }

        if (_uploaderStarted)
        {
            await uploader.StopAsync();
        }
    }

    public async Task SubmitAsync(EditContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var form = Form!;
        var values = await editor.ReadAsync();
        Model.Details = values.Details;
        Model.TagList = form.AllowEditTags ? values.TagList : null;
        Model.DueDate = values.DueDate;
        Model.TargetDate = values.TargetDate;
        Model.ResolutionDate = values.ResolutionDate;

        _messages ??= new ValidationMessageStore(context);
        _messages.Clear();
        Errors = [];
        if (!context.Validate())
        {
            return;
        }

        var result = await tickets.CreateTicketAsync(Model with { }, cancellationToken);
        if (result.Value is { } created)
        {
            navigation.NavigateTo($"/ticket/{created.TicketId}");
            return;
        }

        foreach (var (field, message) in result.Errors.Where(error => error.Key.Length > 0))
        {
            // The API names a field by the form's property, as its model state does.
            _messages.Add(context.Field(field), message);
        }

        Errors = [.. result.Errors.Where(error => error.Key.Length == 0).Select(error => error.Value)];
        context.NotifyValidationStateChanged();
    }
}
