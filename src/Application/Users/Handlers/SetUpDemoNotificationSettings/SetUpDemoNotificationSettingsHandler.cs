using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Users.Domain;
using LanguageExt;

namespace Deskizr.Application.Users.Handlers.SetUpDemoNotificationSettings;

/// <summary>"Create Demo Data" for the notification settings (roadmap item P-025).</summary>
public interface ISetUpDemoNotificationSettingsHandler
{
    Task<Either<Error, Unit>> Handle(Contracts.Users.SetUpDemoNotificationSettings command, CancellationToken cancellationToken);
}

/// <summary>
/// The original's <c>DemoPushNotificationDataManager.SetupDemoPushNotificationData</c> (<c>DemoPushNotificationDataManager.cs:33-101</c>):
/// for the demo administrator, the staff and the regular user, in that order, a setting that is on with an e-mail destination of their
/// address and display name, unless the user has a setting already or an e-mail destination has their address.
/// </summary>
public sealed class SetUpDemoNotificationSettingsHandler(IUserRepository users, IUnitOfWork unitOfWork) : ISetUpDemoNotificationSettingsHandler
{
    public async Task<Either<Error, Unit>> Handle(Contracts.Users.SetUpDemoNotificationSettings command, CancellationToken cancellationToken)
    {
        foreach (var demoUser in (DemoUser[])[DemoUser.Admin, .. DemoUser.Recreated])
        {
            if (await users.NotificationSettingsAsync(demoUser.Id, cancellationToken) is not null
                || await users.EmailDestinationExistsAsync(demoUser.UserName, cancellationToken))
            {
                continue;
            }

            var settings = new SubscriberNotificationSetting { SubscriberId = demoUser.Id, IsEnabled = true };
            settings.Destinations.Add(new NotificationDestination
            {
                SubscriberId = demoUser.Id,
                SubscriberName = demoUser.DisplayName,
                DestinationAddress = demoUser.UserName,
                DestinationType = SubscriberNotificationSetting.EmailDestination,
            });
            users.Add(settings);
        }

        await unitOfWork.SaveAsync(cancellationToken);
        return Unit.Default;
    }
}
