using System.Globalization;
using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Domain;
using LanguageExt;
using Strings = Deskizr.Contracts.Localization.PushNotifications.Strings;
using ValidationTexts = Deskizr.Contracts.Localization.Validation;

namespace Deskizr.Application.Tickets.Handlers.UpdateDeliveryProviderConfiguration;

/// <summary>A delivery provider's configuration saved (roadmap item P-023).</summary>
public interface IUpdateDeliveryProviderConfigurationHandler
{
    Task<Either<Error, Unit>> Handle(Contracts.Tickets.UpdateDeliveryProviderConfiguration command, CancellationToken cancellationToken);
}

/// <summary>
/// The original's <c>ConfigureDeliveryProvider</c> post (<c>PushNotificationSettingsController.cs:114-144</c>): the configuration posted is
/// checked as the original's model binding checks it (a required field left empty, a number that is none, each with its field's message),
/// and then saved with the provider on or off, in its stored entry or a new one. A password left empty keeps the stored one (DEV-19). A
/// provider the original does not have is not found.
/// </summary>
public sealed class UpdateDeliveryProviderConfigurationHandler(INotificationQueueRepository notifications, IUnitOfWork unitOfWork)
    : IUpdateDeliveryProviderConfigurationHandler
{
    /// <summary>ASP.NET MVC's own message for a value its model binding cannot convert, which the original shows for a number that is none.</summary>
    private const string ValueNotValid = "The value '{0}' is not valid for {1}.";

    public async Task<Either<Error, Unit>> Handle(Contracts.Tickets.UpdateDeliveryProviderConfiguration command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (DeliveryProviderTypes.Find(command.Kind) is not { } type)
        {
            return Error.NotFound("No such delivery provider.");
        }

        var settings = await notifications.SettingsAsync(cancellationToken);
        var stored = settings is null ? null : NotificationSettingsRules.Providers(settings.SettingsJson).Single(provider => provider.Type == type).Configuration;
        var (configuration, missing, notNumbers) = NotificationSettingsRules.Configure(type, stored, command.Form.Values);
        var refused = notNumbers.Select(entry => (Field: entry.Field.Name, Message: Format(ValueNotValid, entry.Value, Label(entry.Field))))
            .Concat(missing.Select(field => (Field: field.Name, Message: Format(ValidationTexts.FieldRequired, Label(field)))))
            .ToList();
        if (refused.Count > 0)
        {
            return Error.Invalid(string.Join('\n', refused.Select(entry => entry.Field)), string.Join('\n', refused.Select(entry => entry.Message)));
        }

        if (settings is null)
        {
            settings = new ApplicationPushNotificationSetting { ApplicationName = ApplicationPushNotificationSetting.TicketDesk };
            notifications.Add(settings);
        }

        settings.SettingsJson = NotificationSettingsRules.WithProvider(settings.SettingsJson, type, command.Form.IsEnabled, configuration);
        await unitOfWork.SaveAsync(cancellationToken);
        return Unit.Default;
    }

    private static string Label(ProviderField field) => Strings.ResourceManager.GetString(field.LabelKey, CultureInfo.CurrentUICulture)!;

    private static string Format(string format, params object[] values) => string.Format(CultureInfo.CurrentCulture, format, values);
}
