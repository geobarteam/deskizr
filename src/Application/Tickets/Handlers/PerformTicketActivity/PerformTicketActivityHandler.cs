using System.Globalization;
using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Domain;
using Deskizr.Application.Users.Queries.GetUserDisplayInfo;
using LanguageExt;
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
/// shows the form again with nothing saved; the API answers 403 (DEV-27).
/// </summary>
public sealed class PerformTicketActivityHandler(
    ITicketRepository tickets,
    IUnitOfWork unitOfWork,
    IClock clock,
    IGetUserDisplayInfoQuery userDisplayInfo) : IPerformTicketActivityHandler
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
        var done = TicketWorkflow.Perform(
            ticket,
            activity,
            new TicketActivityChange(values.Comment, values.AssignedTo, values.Priority, values.Reactivate),
            new TicketActivityUser(command.UserId, command.IsAdministrator, command.IsHelpDeskUser),
            clock.Now.ToLocalTime(),
            (recorded, newPriority, assignedTo) => Describe(recorded, newPriority, assignedTo is null ? null : names.GetValueOrDefault(assignedTo)));
        if (!done)
        {
            return Error.Forbidden(DomainStrings.CheckSecurity_NotAuthorized);
        }

        await unitOfWork.SaveAsync(cancellationToken);
        return Unit.Default;
    }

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
