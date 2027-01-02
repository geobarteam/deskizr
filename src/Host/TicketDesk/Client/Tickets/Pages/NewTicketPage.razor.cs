using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client.Shared;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using MudBlazor;
using DomainStrings = Deskizr.Contracts.Localization.Domain.Strings;
using ModelStrings = Deskizr.Contracts.Localization.Models.Strings;

namespace Deskizr.Host.TicketDesk.Client.Tickets.Pages;

public sealed partial class NewTicketPage
{
    /// <summary>The calendars of the dates, by the name of their field.</summary>
    private readonly Dictionary<string, TicketDatePicker> _calendars = [];

    private bool _focusHeading;

    [Inject]
    private INewTicketViewModel ViewModel { get; set; } = default!; // set by the injection

    [Inject]
    private IBrowserDocument Document { get; set; } = default!; // set by the injection

    /// <summary>The form's dates: the field, its label and the text it holds.</summary>
    private (string Name, string Label, string? Text)[] Dates =>
    [
        (nameof(NewTicket.DueDate), DomainStrings.TicketDueDate, ViewModel.Model.DueDate),
        (nameof(NewTicket.TargetDate), DomainStrings.TicketTargetDate, ViewModel.Model.TargetDate),
        (nameof(NewTicket.ResolutionDate), DomainStrings.TicketResolutionDate, ViewModel.Model.ResolutionDate),
    ];

    public async ValueTask DisposeAsync() => await ViewModel.StopEditorsAsync();

    // The router's FocusOnNavigate looks for the heading before the form is there, so the page gives it the focus once it stands.
    protected override async Task OnInitializedAsync()
    {
        await ViewModel.LoadAsync(CancellationToken.None);
        _focusHeading = true;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_focusHeading)
        {
            _focusHeading = false;
            await Document.FocusMainHeadingAsync();
        }

        await ViewModel.StartEditorsAsync();
    }

    private static string ChoiceText(string? value) => string.IsNullOrEmpty(value) ? ModelStrings.SelectList_DefaultItem : value;

    private static string NameOf(NewTicketFormDto form, int? projectId) =>
        form.Projects.FirstOrDefault(project => project.ProjectId == projectId)?.ProjectName ?? ModelStrings.SelectList_DefaultItem;

    private static string? NameOf(IEnumerable<UserOptionDto> users, string? id) => users.FirstOrDefault(user => user.Id == id)?.DisplayName;

    /// <summary>The choices of a list of the settings, none chosen first.</summary>
    private static RenderFragment Choices(IEnumerable<string> values) => builder =>
    {
        foreach (var value in values.Prepend(string.Empty))
        {
            builder.OpenComponent<MudSelectItem<string>>(0);
            builder.SetKey(value);
            builder.AddAttribute(1, nameof(MudSelectItem<string>.Value), value);
            builder.AddAttribute(2, nameof(MudSelectItem<string>.ChildContent), (RenderFragment)(text => text.AddContent(0, ChoiceText(value))));
            builder.CloseComponent();
        }
    };

    private Task TodayAsync(EditContext editContext, string date) => WriteAsync(editContext, date, TicketDates.Write(DateOnly.FromDateTime(DateTime.Today)));

    private Task ClearAsync(EditContext editContext, string date) => WriteAsync(editContext, date, string.Empty);

    /// <summary>Writes the date and closes its calendar, as a picked day does.</summary>
    private Task WriteAsync(EditContext editContext, string date, string text)
    {
        ViewModel.SetDate(editContext, date, text);
        return _calendars[date].CloseAsync(false);
    }

    private Task SubmitAsync(EditContext editContext) => ViewModel.SubmitAsync(editContext, CancellationToken.None);
}
