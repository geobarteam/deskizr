using Deskizr.Contracts.Tickets;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

public sealed class NewTicketViewModel(ITicketServiceDelegate tickets, ITicketEditor editor, NavigationManager navigation, IAttachmentUploader uploader) : INewTicketViewModel
{
    private bool _editorsStarted;

    private bool _uploaderStarted;

    /// <summary>The start of the editors, done once they can be read.</summary>
    private Task _editorsStart = Task.CompletedTask;

    /// <summary>The form whose Create waits for the editors.</summary>
    private NewTicketFormDto? _waiting;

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
            _editorsStart = StartAsync(form);
            await _editorsStart;
        }
    }

    private async Task StartAsync(NewTicketFormDto form)
    {
        await editor.StartAsync(form.IsHtml, form.AllowEditTags);
        if (Model.TempId is { } tempId)
        {
            _uploaderStarted = true;
            await uploader.StartAsync(tempId, null);
        }
    }

    /// <summary>
    /// Waits until the editors can be read: the form stands before their scripts do, and a Create pressed then would otherwise fail and take
    /// what was typed with it. False when this Create is not to go on: another one waits already, or the page was left meanwhile.
    /// </summary>
    private async Task<bool> EditorsReadyAsync(NewTicketFormDto form)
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

    public async Task StopEditorsAsync()
    {
        _waiting = null;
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
        if (!await EditorsReadyAsync(form))
        {
            return;
        }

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
