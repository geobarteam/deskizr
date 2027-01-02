using Deskizr.Contracts.Tickets;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using DesignStrings = Deskizr.Contracts.Localization.DesignSystem.Strings;
using DomainStrings = Deskizr.Contracts.Localization.Domain.Strings;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

public sealed class NewTicketViewModel(ITicketServiceDelegate tickets, ITicketsServiceDelegate lists, ITicketEditor editor, NavigationManager navigation, IAttachmentUploader uploader) : INewTicketViewModel
{
    private static readonly string[] s_dates = [nameof(NewTicket.DueDate), nameof(NewTicket.TargetDate), nameof(NewTicket.ResolutionDate)];

    private bool _editorsStarted;

    private bool _uploaderStarted;

    /// <summary>The start of the editors, done once they can be read.</summary>
    private Task _editorsStart = Task.CompletedTask;

    /// <summary>The form whose Create waits for the editors.</summary>
    private NewTicketFormDto? _waiting;

    private ValidationMessageStore? _messages;

    public NewTicketFormDto? Form { get; private set; }

    public NewTicket Model { get; private set; } = new();

    public IReadOnlyList<string> Tags { get; set; } = [];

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
            DueDate = string.Empty,
            TargetDate = string.Empty,
            ResolutionDate = string.Empty,
            // The form's hidden tempId (TicketController.cs:73, roadmap item P-015): the uploads go under it, none in demo mode.
            TempId = form.DemoMode ? null : Guid.NewGuid(),
        };
        Tags = [];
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
        await editor.StartAsync(form.IsHtml, allowTags: false, hasDates: false);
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

    public void SetDate(EditContext context, string field, string? text)
    {
        var written = TicketDates.Read(text) is { } date ? TicketDates.Write(date) : text ?? string.Empty;
        switch (field)
        {
            case nameof(NewTicket.DueDate):
                Model.DueDate = written;
                break;
            case nameof(NewTicket.TargetDate):
                Model.TargetDate = written;
                break;
            default:
                Model.ResolutionDate = written;
                break;
        }

        var messages = _messages ??= new ValidationMessageStore(context);
        messages.Clear(context.Field(field));
        RefuseWhenNoDate(context, messages, field);
        context.NotifyValidationStateChanged();
    }

    /// <summary>Text that is no date gets its message at its field; an empty date is none.</summary>
    private void RefuseWhenNoDate(EditContext context, ValidationMessageStore messages, string field)
    {
        var (text, label) = field switch
        {
            nameof(NewTicket.DueDate) => (Model.DueDate, DomainStrings.TicketDueDate),
            nameof(NewTicket.TargetDate) => (Model.TargetDate, DomainStrings.TicketTargetDate),
            _ => (Model.ResolutionDate, DomainStrings.TicketResolutionDate),
        };
        if (!string.IsNullOrWhiteSpace(text) && TicketDates.Read(text) is null)
        {
            messages.Add(context.Field(field), DesignStrings.DateNotValid.Replace("{0}", label, StringComparison.Ordinal));
        }
    }

    public async Task<IReadOnlyList<string>> SuggestTagsAsync(string term) =>
        [.. ((await lists.GetTagListAsync(term, CancellationToken.None)).Value ?? []).Select(tag => tag.Text)];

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
        Model.TagList = form.AllowEditTags ? string.Join(',', Tags) : null;

        _messages ??= new ValidationMessageStore(context);
        _messages.Clear();
        foreach (var date in s_dates)
        {
            RefuseWhenNoDate(context, _messages, date);
        }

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
