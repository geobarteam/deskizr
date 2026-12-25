using Deskizr.Application.Shared.Domain;
using LanguageExt;

namespace Deskizr.Application.Users.Handlers.SetUpDemoNotificationSettings;

/// <summary>"Create Demo Data" for the notification settings (roadmap item P-025).</summary>
public interface ISetUpDemoNotificationSettingsHandler
{
    Task<Either<Error, Unit>> Handle(Contracts.Users.SetUpDemoNotificationSettings command, CancellationToken cancellationToken);
}
