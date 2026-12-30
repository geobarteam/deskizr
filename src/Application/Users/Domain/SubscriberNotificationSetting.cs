namespace Deskizr.Application.Users.Domain;

/// <summary>
/// A user's push notification settings (<c>notifications.SubscriberPushNotificationSettings</c>, <c>TicketDesk.PushNotifications</c>):
/// here only for the e-mail destination a saved profile changes. The notification settings themselves are a later roadmap item's.
/// </summary>
public sealed class SubscriberNotificationSetting
{
    public const string EmailDestination = "email";

    public required string SubscriberId { get; set; }

    public bool IsEnabled { get; set; }

    public List<NotificationDestination> Destinations { get; } = [];

    /// <summary>
    /// The original's <c>ResetMailEmailDestination</c> (<c>AccountController.cs:128-142</c>): the e-mail destination of the old address,
    /// or a new one, takes the new address and the new display name.
    /// </summary>
    public void ResetEmailDestination(string? oldEmail, string email, string displayName)
    {
        var destination = Destinations.FirstOrDefault(d => d.DestinationType == EmailDestination && d.DestinationAddress == oldEmail);
        if (destination is null)
        {
            destination = new NotificationDestination { SubscriberId = SubscriberId, DestinationType = EmailDestination };
            Destinations.Add(destination);
        }

        destination.DestinationAddress = email;
        destination.SubscriberName = displayName;
    }

    /// <summary>The subscriber id of the new ticket broadcast's settings (<c>Startup.PushNotifications.cs:101</c>).</summary>
    public const string NewTicketBroadcast = "new ticket broadcast";

    /// <summary>
    /// The original's <c>EnsureBroadcastNotificaitonsConfiguration</c> (<c>Startup.PushNotifications.cs:98-175</c>) on the broadcast's
    /// settings: with a custom address, a destination for it added when it is not there yet (DEV-39); otherwise the e-mail destinations made to match <paramref name="staff"/>
    /// by address and display name, those of nobody there taken out of the list and one added for each one missing; then on or off as the
    /// broadcast is.
    /// </summary>
    public void SetBroadcastDestinations(bool isBroadcastEnabled, bool toCustomAddress, string? address, string? displayName, IReadOnlyCollection<(string? Email, string? DisplayName)> staff)
    {
        ArgumentNullException.ThrowIfNull(staff);
        if (toCustomAddress && !string.IsNullOrEmpty(address))
        {
            // DEV-39: the original adds the custom address again at every start and fails there on the unique index; the port adds it once.
            if (!Destinations.Any(destination => destination.DestinationType == EmailDestination && destination.DestinationAddress == address))
            {
                Destinations.Add(new NotificationDestination { SubscriberId = NewTicketBroadcast, DestinationAddress = address, DestinationType = EmailDestination, SubscriberName = displayName });
            }
        }
        else
        {
            var existing = Destinations.Where(destination => destination.DestinationType == EmailDestination && destination.SubscriberId == NewTicketBroadcast).ToArray();
            foreach (var gone in existing.Where(destination => !staff.Any(user => user.Email == destination.DestinationAddress && user.DisplayName == destination.SubscriberName)))
            {
                Destinations.Remove(gone);
            }

            foreach (var user in staff.Where(user => !existing.Any(destination => user.Email == destination.DestinationAddress && user.DisplayName == destination.SubscriberName)))
            {
                Destinations.Add(new NotificationDestination { SubscriberId = NewTicketBroadcast, DestinationAddress = user.Email, DestinationType = EmailDestination, SubscriberName = user.DisplayName });
            }
        }

        IsEnabled = isBroadcastEnabled;
    }
}
