using Deskizr.Contracts.Tickets;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using DomainStrings = Deskizr.Contracts.Localization.Domain.Strings;
using ModelStrings = Deskizr.Contracts.Localization.Models.Strings;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

public sealed partial class EditTicketFields
{
    /// <summary>The calendars of the dates, by the name of their field.</summary>
    private readonly Dictionary<string, TicketDatePicker> _calendars = [];

    /// <summary>What the API gives for Edit: the ticket's values, the lists, and null for a field this user does not get.</summary>
    [Parameter, EditorRequired]
    public TicketEditFormDto Form { get; set; } = default!; // set by the page

    [Inject]
    private ITicketViewModel ViewModel { get; set; } = default!; // set by the injection

    private TicketEditInput Input => ViewModel.EditInput;

    /// <summary>The form's dates: the field, its label and the text it holds.</summary>
    private (string Name, string Label, string Text)[] Dates =>
    [
        (nameof(TicketEditValues.DueDate), DomainStrings.TicketDueDate, Input.DueDate),
        (nameof(TicketEditValues.TargetDate), DomainStrings.TicketTargetDate, Input.TargetDate),
        (nameof(TicketEditValues.ResolutionDate), DomainStrings.TicketResolutionDate, Input.ResolutionDate),
    ];

    private static string ChoiceText(string? value) => string.IsNullOrEmpty(value) ? ModelStrings.SelectList_DefaultItem : value;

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

    private string ProjectText(int projectId) =>
        Form.Projects.FirstOrDefault(project => project.ProjectId == projectId)?.ProjectName ?? ModelStrings.SelectList_DefaultItem;

    private string? OwnerText(string? id) => Form.Owners?.FirstOrDefault(owner => owner.Id == id)?.DisplayName;

    private string? MessageOf(string field) =>
        ViewModel.EditErrors.Where(error => error.Key == field).Select(error => error.Value).FirstOrDefault();

    private Task TodayAsync(string date) => WriteAsync(date, TicketDates.Write(DateOnly.FromDateTime(DateTime.Today)));

    private Task ClearAsync(string date) => WriteAsync(date, string.Empty);

    /// <summary>Writes the date and closes its calendar, as a picked day does.</summary>
    private Task WriteAsync(string date, string text)
    {
        ViewModel.SetEditDate(date, text);
        return _calendars[date].CloseAsync(false);
    }
}
