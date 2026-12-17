using System.ComponentModel.DataAnnotations;
using Deskizr.Contracts.Localization;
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
