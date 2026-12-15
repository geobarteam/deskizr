using System.Globalization;
using System.Text.Json.Nodes;
using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Domain;
using Deskizr.Contracts.Tickets;
using LanguageExt;
using Microsoft.EntityFrameworkCore;
using Strings = Deskizr.Contracts.Localization.PushNotifications.Strings;

namespace Deskizr.Application.Tickets.Queries.GetDeliveryProviderConfiguration;

/// <summary>A delivery provider's configuration page (roadmap item P-023).</summary>
public interface IGetDeliveryProviderConfigurationQuery
{
    Task<Either<Error, DeliveryProviderConfigurationDto>> Execute(Contracts.Tickets.GetDeliveryProviderConfiguration query, CancellationToken cancellationToken);
}

/// <summary>
/// The original's <c>PushNotificationSettingsController.ConfigureDeliveryProvider</c> and its view (<c>ConfigureDeliveryProvider.cshtml</c>):
/// the provider's name, whether it is on, and each property of its configuration as stored, the defaults of a new configuration while none
/// is; a password never, the field left empty (DEV-19). A provider the original does not have is not found.
/// </summary>
public sealed class GetDeliveryProviderConfigurationQuery(IReadOnlyDataStore store) : IGetDeliveryProviderConfigurationQuery
{
    public async Task<Either<Error, DeliveryProviderConfigurationDto>> Execute(Contracts.Tickets.GetDeliveryProviderConfiguration query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (DeliveryProviderTypes.Find(query.Kind) is not { } type)
        {
            return Error.NotFound("No such delivery provider.");
        }

        var settingsJson = (await store.Query<ApplicationPushNotificationSetting>()
            .SingleOrDefaultAsync(settings => settings.ApplicationName == ApplicationPushNotificationSetting.TicketDesk, cancellationToken))?.SettingsJson;
        var provider = NotificationSettingsRules.Providers(settingsJson).Single(stored => stored.Type == type);
        var configuration = provider.Configuration ?? type.DefaultConfiguration();
        DeliveryProviderFieldDto[] fields = [.. type.Fields.Select(field => new DeliveryProviderFieldDto(
            field.Name,
            Text(field.LabelKey)!,
            field.Type.ToString().ToLowerInvariant(),
            Shown(field, DeliveryProviderType.ValueOf(configuration, field)),
            Text(field.PromptKey),
            Text(field.DescriptionKey)))];
        return new DeliveryProviderConfigurationDto(type.AssemblyQualifiedName, Text(type.NameKey)!, provider.IsEnabled, fields);
    }

    /// <summary>A value as its field shows it: a checkbox <c>true</c> or <c>false</c>, a number in digits, a text as stored, a password never.</summary>
    private static string? Shown(ProviderField field, JsonNode? value) => field.Type switch
    {
        ProviderFieldType.Password => null,
        ProviderFieldType.Checkbox => value is not null && value.GetValue<bool>() ? "true" : "false",
        ProviderFieldType.Number => value?.GetValue<int>().ToString(CultureInfo.InvariantCulture),
        _ => value?.GetValue<string>(),
    };

    private static string? Text(string? key) => key is null ? null : Strings.ResourceManager.GetString(key, CultureInfo.CurrentUICulture);
}
