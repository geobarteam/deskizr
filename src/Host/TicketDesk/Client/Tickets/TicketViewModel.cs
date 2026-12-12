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
}

public sealed class TicketViewModel(ITicketServiceDelegate tickets, NavigationManager navigation) : ITicketViewModel
{
    public TicketDto? Ticket { get; private set; }

    public async Task LoadAsync(int? ticketId, CancellationToken cancellationToken)
    {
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
