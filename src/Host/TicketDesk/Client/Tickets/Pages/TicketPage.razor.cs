using System.Globalization;
using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client.Shared;
using Microsoft.AspNetCore.Components;
using DomainStrings = Deskizr.Contracts.Localization.Domain.Strings;
using TicketTexts = Deskizr.Contracts.Localization.Views.Ticket.Index;

namespace Deskizr.Host.TicketDesk.Client.Tickets.Pages;

public sealed partial class TicketPage
{
    private bool _focusHeading;

    [Inject]
    private ITicketViewModel ViewModel { get; set; } = default!; // set by the injection

    [Inject]
    private IBrowserDocument Document { get; set; } = default!; // set by the injection

    /// <summary>The ticket of the address; none, the ticket center.</summary>
    [Parameter]
    public int? TicketId { get; set; }

    // The router's FocusOnNavigate looks for the heading before the ticket is there, so the page gives it the focus once it stands.
    protected override async Task OnParametersSetAsync()
    {
        await ViewModel.LoadAsync(TicketId, CancellationToken.None);
        _focusHeading = ViewModel.Ticket is not null;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_focusHeading)
        {
            _focusHeading = false;
            await Document.FocusMainHeadingAsync();
        }

        await ViewModel.StartCommentEditorAsync();
    }

    /// <summary>The panel beside the details (<c>_TicketDetails.cshtml</c>), in its order.</summary>
    private static (string Label, string?[] Values)[] PanelOf(TicketDto ticket) =>
    [
        (DomainStrings.TicketTicketStatus, [ticket.TicketStatusName]),
        (DomainStrings.TicketDueDate, [Day(ticket.DueDate)]),
        (DomainStrings.TicketTargetDate, [Day(ticket.TargetDate)]),
        (DomainStrings.TicketResolutionDate, [Day(ticket.ResolutionDate)]),
        (DomainStrings.TicketLastUpdateBy, [ticket.LastUpdateByName]),
        (DomainStrings.TicketLastUpdateDate, [TicketViewModel.DateAndTime(ticket.LastUpdateDate)]),
        (DomainStrings.TicketCurrentStatusSetBy, [ticket.CurrentStatusSetByName]),
        (DomainStrings.TicketCurrentStatusDate, [TicketViewModel.DateAndTime(ticket.CurrentStatusDate)]),
        (DomainStrings.TicketCreatedBy, [ticket.CreatedByName]),
        (DomainStrings.TicketCreatedDate, [TicketViewModel.DateAndTime(ticket.CreatedDate)]),
        (DomainStrings.TicketEstimatedDuration, [ticket.EstimatedDuration?.ToString(CultureInfo.CurrentCulture)]),
        (DomainStrings.TicketActualDuration, [ticket.ActualDuration?.ToString(CultureInfo.CurrentCulture)]),
        (TicketTexts.Subscribers, [.. ticket.Subscribers]),
    ];

    private static string? Day(DateTimeOffset? date) => date?.Date.ToString("d", CultureInfo.CurrentCulture);

    private Task ChangeSubscriptionAsync() => ViewModel.ChangeSubscriptionAsync(CancellationToken.None);

    private Task OpenActivityAsync(string activity) => ViewModel.OpenActivityAsync(activity, CancellationToken.None);

    private Task SubmitActivityAsync() => ViewModel.SubmitActivityAsync(CancellationToken.None);

    private Task CancelActivityAsync() => ViewModel.CancelActivityAsync();

    private IEnumerable<string> EditMessages(string field) =>
        ViewModel.EditErrors.Where(error => error.Key == field).Select(error => error.Value);
}
