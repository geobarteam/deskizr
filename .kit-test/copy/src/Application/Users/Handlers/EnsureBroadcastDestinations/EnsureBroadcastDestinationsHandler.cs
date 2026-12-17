using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Users.Domain;
using Deskizr.Contracts.Users;
using LanguageExt;

namespace Deskizr.Application.Users.Handlers.EnsureBroadcastDestinations;

/// <summary>The new ticket broadcast's destinations at the API's start (roadmap item P-021).</summary>
public interface IEnsureBroadcastDestinationsHandler
{
    Task<Either<Error, Unit>> Handle(Contracts.Users.EnsureBroadcastDestinations command, CancellationToken cancellationToken);
}

/// <summary>
/// The original's <c>EnsureBroadcastNotificaitonsConfiguration</c> (<c>Startup.PushNotifications.cs:98-175</c>): the broadcast's settings,
/// made when there are none, their destinations set from the settings or from the help desk users and the administrators
/// (<c>GetTdHelpDeskUsers</c> and <c>GetTdTdAdministrators</c>, one each by user name, address and display name), and saved.
/// </summary>
public sealed class EnsureBroadcastDestinationsHandler(IUserRepository users, IUnitOfWork unitOfWork) : IEnsureBroadcastDestinationsHandler
{
    public async Task<Either<Error, Unit>> Handle(Contracts.Users.EnsureBroadcastDestinations command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var settings = await users.NotificationSettingsAsync(SubscriberNotificationSetting.NewTicketBroadcast, cancellationToken);
        if (settings is null)
        {
            settings = new SubscriberNotificationSetting { SubscriberId = SubscriberNotificationSetting.NewTicketBroadcast, IsEnabled = true };
            users.Add(settings);
        }

        var helpDesk = await users.UsersInRoleAsync(TicketDeskRoles.HelpDeskUsers, cancellationToken);
        var administrators = await users.UsersInRoleAsync(TicketDeskRoles.Administrators, cancellationToken);
        var staff = helpDesk.Concat(administrators)
            .DistinctBy(user => (user.UserName, user.Email, user.DisplayName))
            .Select(user => ((string?)user.Email, (string?)user.DisplayName))
            .ToArray();
        settings.SetBroadcastDestinations(command.IsBroadcastEnabled, command.ToCustomAddress, command.Address, command.DisplayName, staff);
        await unitOfWork.SaveAsync(cancellationToken);
        return Unit.Default;
    }
}
