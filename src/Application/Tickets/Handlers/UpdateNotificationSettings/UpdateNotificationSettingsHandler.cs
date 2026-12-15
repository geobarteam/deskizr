using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Domain;
using Deskizr.Application.Tickets.Queries.GetNotificationSettings;
using Deskizr.Contracts.Tickets;
using LanguageExt;

namespace Deskizr.Application.Tickets.Handlers.UpdateNotificationSettings;

/// <summary>The push notification settings saved (roadmap item P-023).</summary>
public interface IUpdateNotificationSettingsHandler
{
    /// <summary>The page again, as the original shows it after its post.</summary>
    Task<Either<Error, NotificationSettingsDto>> Handle(Contracts.Tickets.UpdateNotificationSettings command, CancellationToken cancellationToken);
}

/// <summary>
/// The original's <c>PushNotificationSettingsController.Index</c> post (<c>PushNotificationSettingsController.cs:56-73</c>): the settings
/// (the defaults when none are stored) changed and saved with the delivery providers kept, the site root URL saved in the application
/// settings without its last slash; the background notification work then reads the settings again, as the original's restart makes it.
/// </summary>
public sealed class UpdateNotificationSettingsHandler(
    INotificationQueueRepository notifications,
    IApplicationSettingRepository applicationSettings,
    IUnitOfWork unitOfWork,
    INotificationSettingsGateway background,
    IGetNotificationSettingsQuery page) : IUpdateNotificationSettingsHandler
{
    public async Task<Either<Error, NotificationSettingsDto>> Handle(Contracts.Tickets.UpdateNotificationSettings command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var form = command.Settings;
        var settings = await notifications.SettingsAsync(cancellationToken);
        if (settings is null)
        {
            settings = new ApplicationPushNotificationSetting { ApplicationName = ApplicationPushNotificationSetting.TicketDesk };
            notifications.Add(settings);
        }

        settings.SettingsJson = NotificationSettingsRules.Change(settings.SettingsJson, new NotificationSettingsValues(
            form.IsEnabled,
            form.IsBackgroundQueueEnabled,
            form.DeliveryIntervalMinutes!.Value,
            form.RetryAttempts!.Value,
            form.RetryIntervalMinutes!.Value,
            form.IsBroadcastEnabled,
            form.BroadcastMode,
            Text(form.SendToCustomEmailAddress),
            Text(form.SendToCustomEmailDisplayName),
            form.ExcludeSubscriberEvents,
            form.IsConsolidationEnabled,
            form.InitialConsolidationDelayMinutes!.Value,
            form.MaxConsolidationDelayMinutes!.Value));
        var application = await applicationSettings.FindAsync(cancellationToken);
        if (application is null)
        {
            application = ApplicationSetting.Default();
            applicationSettings.Add(application);
        }

        application.ChangeSiteRootUrl(form.SiteRootUrl);
        await unitOfWork.SaveAsync(cancellationToken);
        background.Changed();
        return await page.Execute(new GetNotificationSettings(command.DemoMode), cancellationToken);
    }

    /// <summary>A text left empty is stored as null, as the original's model binding leaves it.</summary>
    private static string? Text(string? value) => string.IsNullOrEmpty(value) ? null : value;
}
