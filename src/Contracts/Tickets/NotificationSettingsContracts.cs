using System.ComponentModel.DataAnnotations;
using Deskizr.Contracts.Localization;
using Refit;
using Strings = Deskizr.Contracts.Localization.PushNotifications.Strings;

namespace Deskizr.Contracts.Tickets;

/// <summary>
/// The push notification settings form (the original's <c>Views/PushNotificationSettings/Index.cshtml</c> and the post of
/// <c>PushNotificationSettingsController.Index</c>, <c>ApplicationPushNotificationSetting.cs</c>): the same fields, labels and messages, from
/// the same resources, on the client's form and on the API. The numbers are required, as the original's value types are; the custom
/// broadcast address must be an e-mail address. The site root URL is the application settings' client setting <c>DefaultSiteRootUrl</c>.
/// </summary>
public sealed record NotificationSettingsForm
{
    [Display(Name = nameof(Strings.NotificationsEnabled), Prompt = nameof(Strings.NotificationsEnabled_Prompt), ResourceType = typeof(Strings))]
    public bool IsEnabled { get; set; }

    [Display(Name = nameof(Strings.BackgroundQueueEnabled), Prompt = nameof(Strings.BackgroundQueueEnabled_Prompt), ResourceType = typeof(Strings))]
    public bool IsBackgroundQueueEnabled { get; set; }

    public string? SiteRootUrl { get; set; }

    [Required(ErrorMessageResourceName = nameof(Validation.FieldRequired), ErrorMessageResourceType = typeof(Validation))]
    [Display(Name = nameof(Strings.DeliveryAttemptInterval), ResourceType = typeof(Strings))]
    public int? DeliveryIntervalMinutes { get; set; }

    [Required(ErrorMessageResourceName = nameof(Validation.FieldRequired), ErrorMessageResourceType = typeof(Validation))]
    [Display(Name = nameof(Strings.NumberOfRetryAttempts), ResourceType = typeof(Strings))]
    public int? RetryAttempts { get; set; }

    [Required(ErrorMessageResourceName = nameof(Validation.FieldRequired), ErrorMessageResourceType = typeof(Validation))]
    [Display(Name = nameof(Strings.InitialRetryInterval), ResourceType = typeof(Strings))]
    public int? RetryIntervalMinutes { get; set; }

    [Display(Name = nameof(Strings.IsBroadcastEnabled), Prompt = nameof(Strings.IsBroadcastEnabled_Prompt), ResourceType = typeof(Strings))]
    public bool IsBroadcastEnabled { get; set; }

    /// <summary>0: all administrators and help desk staff; 1: the custom address (<c>PushNotificationBroadcastMode</c>).</summary>
    [Display(Name = nameof(Strings.BroadcastMode), ResourceType = typeof(Strings))]
    public int BroadcastMode { get; set; }

    [Display(Name = nameof(Strings.SendToCustomEmailDisplayName), ResourceType = typeof(Strings))]
    public string? SendToCustomEmailDisplayName { get; set; }

    /// <summary>The custom address; a field left empty is none, as the original's model binding makes it, so it is no wrong address.</summary>
    [EmailAddress]
    [Display(Name = nameof(Strings.SendToCustomEmailAddress), ResourceType = typeof(Strings))]
    public string? SendToCustomEmailAddress { get; set => field = string.IsNullOrEmpty(value) ? null : value; }

    [Display(Name = nameof(Strings.ExcludeSubscribersOwnEvents), Prompt = nameof(Strings.ExcludeSubscribersOwnEvents_Prompt), ResourceType = typeof(Strings))]
    public bool ExcludeSubscriberEvents { get; set; }

    [Display(Name = nameof(Strings.ConsolidateNotifications), Prompt = nameof(Strings.ConsolidateNotifications_Prompt), ResourceType = typeof(Strings))]
    public bool IsConsolidationEnabled { get; set; }

    [Required(ErrorMessageResourceName = nameof(Validation.FieldRequired), ErrorMessageResourceType = typeof(Validation))]
    [Display(Name = nameof(Strings.InitialConsolidationDelay), ResourceType = typeof(Strings))]
    public int? InitialConsolidationDelayMinutes { get; set; }

    [Required(ErrorMessageResourceName = nameof(Validation.FieldRequired), ErrorMessageResourceType = typeof(Validation))]
    [Display(Name = nameof(Strings.MaximumConsolidationDelay), ResourceType = typeof(Strings))]
    public int? MaxConsolidationDelayMinutes { get; set; }
}

/// <summary>A delivery provider of the list: the type name the original stores, its kind (<c>smtp</c> or <c>sendgrid</c>), its name and whether it is on.</summary>
public sealed record DeliveryProviderDto(string ProviderAssemblyQualifiedName, string Kind, string Name, bool IsEnabled);

/// <summary>
/// The push notification settings page: in demo mode only its alert; otherwise the stored settings, the site root URL stored (empty when
/// none is) and the delivery providers.
/// </summary>
public sealed record NotificationSettingsDto(bool DemoMode, NotificationSettingsForm Settings, DeliveryProviderDto[] Providers);

/// <summary>
/// A field of a provider's configuration form (the original's <c>Views/PushNotificationSettings/ConfigureDeliveryProvider.cshtml:55-88</c>):
/// its name, label, input type (<c>text</c>, <c>number</c>, <c>password</c>, <c>email</c> or <c>checkbox</c>), its value as stored (never a
/// secret's, DEV-19), the prompt of a checkbox and the help text.
/// </summary>
public sealed record DeliveryProviderFieldDto(string Name, string Label, string Type, string? Value, string? Prompt, string? Description);

/// <summary>A delivery provider's configuration page: its type name, its name, whether it is on, and its fields in their order.</summary>
public sealed record DeliveryProviderConfigurationDto(string ProviderAssemblyQualifiedName, string Name, bool IsEnabled, DeliveryProviderFieldDto[] Fields);

/// <summary>A provider's configuration posted: on or off, and each field's value by its name (a checkbox <c>true</c> or <c>false</c>).</summary>
public sealed record DeliveryProviderForm
{
    public bool IsEnabled { get; set; }

    public Dictionary<string, string?> Values { get; set; } = [];
}

/// <summary>The API's own query (roadmap item P-023): the push notification settings page.</summary>
public sealed record GetNotificationSettings(bool DemoMode);

/// <summary>The API's own command (roadmap item P-023): the push notification settings saved.</summary>
public sealed record UpdateNotificationSettings(NotificationSettingsForm Settings, bool DemoMode);

/// <summary>The API's own query (roadmap item P-023): a delivery provider's configuration page.</summary>
public sealed record GetDeliveryProviderConfiguration(string Kind);

/// <summary>The API's own command (roadmap item P-023): a delivery provider's configuration saved.</summary>
public sealed record UpdateDeliveryProviderConfiguration(string Kind, DeliveryProviderForm Form);

/// <summary>
/// The push notification settings' API for administrators (roadmap item P-023; the original's <c>PushNotificationSettingsController</c>),
/// its forms posted as JSON (DEV-7): the routes equal the controller's.
/// </summary>
public interface INotificationSettingsApi
{
    [Get("/api/admin/push-notification-settings")]
    Task<NotificationSettingsDto> GetAsync(CancellationToken cancellationToken);

    /// <summary>The settings saved; the page again, as the original shows it after its post.</summary>
    [Post("/api/admin/push-notification-settings")]
    Task<NotificationSettingsDto> UpdateAsync([Body] NotificationSettingsForm settings, CancellationToken cancellationToken);

    [Get("/api/admin/push-notification-settings/providers/{kind}")]
    Task<DeliveryProviderConfigurationDto> GetProviderAsync(string kind, CancellationToken cancellationToken);

    [Post("/api/admin/push-notification-settings/providers/{kind}")]
    Task UpdateProviderAsync(string kind, [Body] DeliveryProviderForm form, CancellationToken cancellationToken);
}
