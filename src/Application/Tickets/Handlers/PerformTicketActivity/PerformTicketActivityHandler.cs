using System.Globalization;
using System.Text;
using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Domain;
using Deskizr.Application.Users.Queries.GetUserDisplayInfo;
using LanguageExt;
using ControllerStrings = Deskizr.Contracts.Localization.Controllers.Strings;
using DomainStrings = Deskizr.Contracts.Localization.Domain.Strings;

namespace Deskizr.Application.Tickets.Handlers.PerformTicketActivity;

/// <summary>An activity's post on a ticket's page (roadmap item P-012).</summary>
public interface IPerformTicketActivityHandler
{
    /// <summary>The activity performed; not found for a ticket or an activity that does not exist, forbidden where the ticket and the role do not allow it.</summary>
    Task<Either<Error, Unit>> Handle(Contracts.Tickets.PerformTicketActivity command, CancellationToken cancellationToken);
}

/// <summary>
/// The original's <c>TicketActivityController</c> posts (<c>TicketActivityController.cs:74-302</c>) through <c>TicketActionManager</c>: the
/// ticket changed by the activity and saved once, its event described in the request's culture as <c>TicketTextUtility.GetTicketEventDescription</c>
/// describes it, with the display name of the user assigned and the priority changed. The original catches its <c>SecurityException</c> and
/// shows the form again with nothing saved; the API answers 403 (DEV-27). A ticket saved is queued for the search index (P-016, DEV-13).
/// </summary>
public sealed class PerformTicketActivityHandler(
    ITicketRepository tickets,
    IUnitOfWork unitOfWork,
    IClock clock,
    IGetUserDisplayInfoQuery userDisplayInfo,
    ServerCultureSetting serverCulture,
    IAttachmentStoreGateway attachments,
    ISearchIndexQueueGateway searchIndex,
    INotificationQueueGateway notifications) : IPerformTicketActivityHandler
{
    public async Task<Either<Error, Unit>> Handle(Contracts.Tickets.PerformTicketActivity command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var ticket = await tickets.FindAsync(command.TicketId, cancellationToken);
        if (ticket is null)
        {
            return Error.NotFound($"No ticket {command.TicketId}.");
        }

        if (!TicketActivityNames.TryParse(command.Activity, out var activity))
        {
            return Error.NotFound($"No activity {command.Activity}.");
        }

        var names = (await userDisplayInfo.Execute(new Contracts.Users.GetUserDisplayInfo(), cancellationToken)).IfLeft([])
            .ToDictionary(user => user.Id, user => user.DisplayName);
        var values = command.Values;
        if (activity == TicketActivity.EditTicketInfo)
        {
            return await EditAsync(ticket, command, names, cancellationToken);
        }

        var comment = values.Comment;
        if (activity == TicketActivity.ModifyAttachments)
        {
            // Edit Attachments (roadmap item P-015, TicketActivityController.cs:154-208): nothing in demo mode; otherwise, once the user may
            // use it on the ticket (DEV-35), the removed files deleted, the pending ones attached, and both listed after the comment.
            if (command.DemoMode)
            {
                return Unit.Default;
            }

            if (!TicketActivities.ValidFor(ticket, command.UserId, command.IsAdministrator, command.IsHelpDeskUser, isInternalUser: true).Contains(activity))
            {
                return Error.Forbidden(DomainStrings.CheckSecurity_NotAuthorized);
            }

            var removed = TicketAttachments.RemovedFiles(values.DeleteFiles).Where(TicketAttachments.IsPlainFileName).ToArray();
            foreach (var file in removed)
            {
                attachments.DeleteAttachment(ticket.TicketId, file);
            }

            var added = values.TempId is { } tempId ? attachments.CommitPending(tempId, ticket.TicketId) : [];
            comment = TicketAttachments.ModifiedComment(comment, removed, added, ControllerStrings.RemovedFiles, ControllerStrings.NewFiles);
        }

        var done = TicketWorkflow.Perform(
            ticket,
            activity,
            new TicketActivityChange(comment, values.AssignedTo, values.Priority, values.Reactivate),
            new TicketActivityUser(command.UserId, command.IsAdministrator, command.IsHelpDeskUser),
            clock.Now.ToLocalTime(),
            (recorded, newPriority, assignedTo) => Describe(recorded, newPriority, assignedTo is null ? null : names.GetValueOrDefault(assignedTo)));
        if (!done)
        {
            return Error.Forbidden(DomainStrings.CheckSecurity_NotAuthorized);
        }

        await SaveAsync(ticket, cancellationToken);
        return Unit.Default;
    }

    /// <summary>
    /// The ticket saved once, then queued for the search index (P-016, DEV-13) and the events the save added for the notification queue
    /// (P-021, <c>TdDomainContext.RaiseNotificationsCreated</c>).
    /// </summary>
    private async Task SaveAsync(Ticket ticket, CancellationToken cancellationToken)
    {
        var added = ticket.TicketEvents.Where(ticketEvent => ticketEvent.EventId == 0).ToArray();
        await unitOfWork.SaveAsync(cancellationToken);
        searchIndex.Enqueue([ticket.TicketId]);
        notifications.Enqueue([.. added.Select(ticketEvent => ticketEvent.EventId)], []);
    }

    /// <summary>MVC 5's message for a posted value its binding cannot read (<c>Common_ValueNotValidForProperty</c>, the original ships no language pack of MVC).</summary>
    private static readonly CompositeFormat s_valueNotValid = CompositeFormat.Parse("The value '{0}' is invalid.");

    /// <summary>
    /// Edit (roadmap item P-013, the original's <c>TicketActivityController.EditTicketInfo</c> and <c>PerformTicketAction</c>): the durations
    /// read in the server's culture, each one that is no number refused at its field with the binding's message; the details none when their
    /// HTML holds no text (<c>StripHtmlWhenEmpty</c>); the project's name looked up; then the domain's Edit, refused (403), or invalid where the
    /// original's save fails (400, no field: its form shows no message), or saved.
    /// </summary>
    private async Task<Either<Error, Unit>> EditAsync(
        Ticket ticket, Contracts.Tickets.PerformTicketActivity command, Dictionary<string, string> names, CancellationToken cancellationToken)
    {
        var values = command.Values.Edit ?? new Contracts.Tickets.TicketEditValues(ticket.ProjectId, null, null, null, null, null, null, null, null, null, null, null, null);
        var estimated = ReadNumber(values.EstimatedDuration);
        var actual = ReadNumber(values.ActualDuration);
        var refused = new[] { (Field: nameof(values.EstimatedDuration), Text: values.EstimatedDuration, Read: estimated), (Field: nameof(values.ActualDuration), Text: values.ActualDuration, Read: actual) }
            .Where(duration => !duration.Read.Valid)
            .ToArray();
        if (refused.Length > 0)
        {
            // One error for both durations: each field on its own line, with its message on the same line of the message.
            return Error.Invalid(
                string.Join('\n', refused.Select(duration => duration.Field)),
                string.Join('\n', refused.Select(duration => string.Format(CultureInfo.CurrentCulture, s_valueNotValid, duration.Text))));
        }

        var edit = new TicketEdit(
            values.ProjectId,
            await tickets.ProjectNameAsync(values.ProjectId, cancellationToken),
            values.Title,
            values.TicketType,
            values.Category,
            values.Priority,
            values.TagList,
            values.DueDate,
            values.TargetDate,
            values.ResolutionDate,
            estimated.Value,
            actual.Value,
            NewTickets.StripHtmlWhenEmpty(values.Details),
            values.Owner);
        var texts = new TicketEditTexts(
            DomainStrings.Changes_Title, DomainStrings.Changes_From_To, DomainStrings.TicketTitle, DomainStrings.TicketProject, DomainStrings.TicketDetails,
            DomainStrings.TicketTagList, DomainStrings.TicketPriority, DomainStrings.TicketDueDate, DomainStrings.TicketTargetDate, DomainStrings.TicketResolutionDate,
            DomainStrings.TicketTicketType, DomainStrings.TicketCategory, DomainStrings.TicketEstimatedDuration, DomainStrings.TicketActualDuration, DomainStrings.TicketOwner);
        var outcome = TicketWorkflow.Edit(
            ticket,
            edit,
            command.Values.Comment,
            new TicketActivityUser(command.UserId, command.IsAdministrator, command.IsHelpDeskUser),
            (await tickets.SettingsAsync(cancellationToken)).Permissions(),
            clock.Now.ToLocalTime(),
            texts,
            userId => userId is null ? null : names.GetValueOrDefault(userId),
            CultureInfo.CurrentCulture,
            Describe(TicketActivity.EditTicketInfo, null, null));
        switch (outcome)
        {
            case TicketEditOutcome.Refused:
                return Error.Forbidden(DomainStrings.CheckSecurity_NotAuthorized);
            case TicketEditOutcome.Invalid:
                return Error.Invalid("The ticket could not be saved.");
            default:
                await SaveAsync(ticket, cancellationToken);
                return Unit.Default;
        }
    }

    /// <summary>A posted duration as the original's binding reads it, in the server's culture: none for nothing typed, not valid for text that is no number.</summary>
    private (bool Valid, decimal? Value) ReadNumber(string? text) =>
        string.IsNullOrWhiteSpace(text) ? (true, null)
        : decimal.TryParse(text, NumberStyles.Number, serverCulture.Culture, out var number) ? (true, number)
        : (false, null);

    /// <summary>The original's <c>TicketTextUtility.GetTicketEventDescription</c>: the activity's text with the user's name, and the new priority after it.</summary>
    private static string Describe(TicketActivity activity, string? newPriority, string? userName)
    {
        var text = DomainStrings.ResourceManager.GetString("TicketActivity" + activity, DomainStrings.Culture)!;
        if (!string.IsNullOrEmpty(userName))
        {
            text = string.Format(CultureInfo.CurrentCulture, text, userName);
        }

        // The resource of the request's culture, so no format is cached.
        var priorityText = DomainStrings.TicketActivityPriority;
        return string.IsNullOrEmpty(newPriority) ? text : text + string.Format(CultureInfo.CurrentCulture, priorityText, newPriority);
    }
}
