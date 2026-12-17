using System.Globalization;
using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Domain;
using Deskizr.Application.Users.Queries.GetUserDisplayInfo;
using Deskizr.Contracts.Tickets;
using LanguageExt;
using ControllerStrings = Deskizr.Contracts.Localization.Controllers.Strings;
using DomainStrings = Deskizr.Contracts.Localization.Domain.Strings;

namespace Deskizr.Application.Tickets.Handlers.CreateTicket;

/// <summary>The new ticket form's post (roadmap item P-011).</summary>
public interface ICreateTicketHandler
{
    /// <summary>The ticket created; invalid, with its field, for an HTML text that holds nothing or a duration the culture cannot read.</summary>
    Task<Either<Error, CreatedTicketDto>> Handle(Contracts.Tickets.CreateTicket command, CancellationToken cancellationToken);
}

/// <summary>
/// The original's <c>TicketController.New</c> post (<c>TicketController.cs:80-116, 185-193</c>) after the form's data annotations: an HTML
/// text that holds nothing is refused as the Details' required message; the durations and the dates are read in the request's culture as
/// MVC's binding and <c>Ticket.DueDateAsString</c> read them, a date that is none left empty; then the ticket added as the domain's save
/// adds it (<c>TdDomainContext.PrePopulateNewTicket</c>), its event described in the request's culture with the owner's display name. The
/// form's pending files are attached once the ticket is saved (P-015, <c>TicketController.CreateTicketAsync</c>); the event notifications are
/// P-014's; the ticket saved is queued for the search index (P-016, DEV-13), and its create event for the notification queue as an event and
/// as a new ticket (P-021, <c>TdDomainContext.RaiseEntityChangeEvents</c>).
/// </summary>
public sealed class CreateTicketHandler(
    ITicketRepository tickets,
    IUnitOfWork unitOfWork,
    IClock clock,
    IGetUserDisplayInfoQuery userDisplayInfo,
    IAttachmentStoreGateway attachments,
    ISearchIndexQueueGateway searchIndex,
    INotificationQueueGateway notifications) : ICreateTicketHandler
{
    public async Task<Either<Error, CreatedTicketDto>> Handle(Contracts.Tickets.CreateTicket command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var form = command.Ticket;
        var details = form.IsHtml ? NewTickets.StripHtmlWhenEmpty(form.Details) : form.Details;
        if (string.IsNullOrEmpty(details))
        {
            return Error.Invalid(nameof(NewTicket.Details), ControllerStrings.RequiredField);
        }

        if (!TryDuration(form.EstimatedDuration, out var estimated))
        {
            return NotValid(nameof(NewTicket.EstimatedDuration), form.EstimatedDuration!, DomainStrings.TicketEstimatedDuration);
        }

        if (!TryDuration(form.ActualDuration, out var actual))
        {
            return NotValid(nameof(NewTicket.ActualDuration), form.ActualDuration!, DomainStrings.TicketActualDuration);
        }

        var values = new NewTicketValues(
            form.ProjectId!.Value,
            form.Title!,
            form.TicketType!,
            form.Category!,
            form.Priority,
            form.AffectsCustomer,
            Date(form.DueDate),
            Date(form.TargetDate),
            Date(form.ResolutionDate),
            estimated,
            actual,
            form.TagList,
            details,
            form.IsHtml,
            form.Owner,
            form.AssignedTo);
        var activity = NewTickets.CreatedActivity(form.Owner, command.UserId);
        var owner = activity == TicketActivity.Create ? command.UserId : form.Owner!;
        var ownerName = (await userDisplayInfo.Execute(new Contracts.Users.GetUserDisplayInfo(), cancellationToken)).IfLeft([])
            .FirstOrDefault(user => user.Id == owner)?.DisplayName;
        var template = activity == TicketActivity.Create ? DomainStrings.TicketActivityCreate : DomainStrings.TicketActivityCreateOnBehalfOf;

        var ticket = NewTickets.Create(values, command.UserId, clock.Now.ToLocalTime(), NewTickets.EventDescription(template, ownerName));
        tickets.Add(ticket);
        await unitOfWork.SaveAsync(cancellationToken);
        searchIndex.Enqueue([ticket.TicketId]);
        int[] created = [.. ticket.TicketEvents.Select(ticketEvent => ticketEvent.EventId)];
        notifications.Enqueue(created, created);
        if (form.TempId is { } tempId)
        {
            attachments.CommitPending(tempId, ticket.TicketId);
        }

        return new CreatedTicketDto(ticket.TicketId);
    }

    /// <summary>MVC's message of a value its binding cannot read.</summary>
    private static Error NotValid(string field, string value, string displayName) =>
        Error.Invalid(field, string.Format(CultureInfo.CurrentCulture, "The value '{0}' is not valid for {1}.", value, displayName));

    /// <summary>A duration as MVC binds a decimal: nothing typed is none, otherwise a number of the request's culture.</summary>
    private static bool TryDuration(string? text, out decimal? value)
    {
        value = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        if (!decimal.TryParse(text, NumberStyles.Number, CultureInfo.CurrentCulture, out var parsed))
        {
            return false;
        }

        value = parsed;
        return true;
    }

    /// <summary>The original's <c>DueDateAsString</c> setter: nothing typed, or a text that is no date, is none.</summary>
    private static DateTimeOffset? Date(string? text) =>
        !string.IsNullOrWhiteSpace(text) && DateTime.TryParse(text, CultureInfo.CurrentCulture, DateTimeStyles.None, out var date) ? new DateTimeOffset(date) : null;
}
