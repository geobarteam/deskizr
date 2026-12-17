using Deskizr.Application.Users.Domain;
using Shouldly;

namespace Deskizr.Test.Unit.Users;

/// <summary>
/// Roadmap item P-021: the new ticket broadcast's destinations at start (<c>Startup.PushNotifications.cs:98-175</c>). Written after the
/// code, for the mutation check's survivors (T-2).
/// </summary>
public sealed class BroadcastDestinationsTests
{
    private static readonly (string?, string?)[] s_staff = [("staff@example.com", "HelpDesk User"), ("admin@example.com", "Admin User")];

    [Theory]
    [Trait("Item", "P-021")]
    [InlineData(true, "desk@example.org", "Old User old@example.com; Desk desk@example.org")]
    [InlineData(true, "", "HelpDesk User staff@example.com; Admin User admin@example.com")]
    [InlineData(false, "desk@example.org", "HelpDesk User staff@example.com; Admin User admin@example.com")]
    public void The_destinations_follow_the_custom_address_or_the_staff(bool toCustomAddress, string address, string expected)
    {
        var settings = Broadcast(("old@example.com", "Old User", "email"));

        settings.SetBroadcastDestinations(true, toCustomAddress, address, "Desk", s_staff);

        Destinations(settings).ShouldBe(expected);
    }

    [Fact]
    [Trait("Item", "P-021")]
    public void A_staff_destination_is_kept_by_address_and_name_and_other_kinds_are_left()
    {
        var settings = Broadcast(("staff@example.com", "HelpDesk User", "email"), ("admin@example.com", "Someone Else", "email"), ("admin@example.com", "Admin User", "sms"));

        settings.SetBroadcastDestinations(false, false, null, null, s_staff);

        Destinations(settings).ShouldBe("HelpDesk User staff@example.com; Admin User admin@example.com sms; Admin User admin@example.com");
        settings.IsEnabled.ShouldBeFalse();
        settings.Destinations.ShouldAllBe(destination => destination.SubscriberId == "new ticket broadcast");
    }

    private static SubscriberNotificationSetting Broadcast(params (string Address, string Name, string Type)[] destinations)
    {
        var settings = new SubscriberNotificationSetting { SubscriberId = SubscriberNotificationSetting.NewTicketBroadcast, IsEnabled = true };
        settings.Destinations.AddRange(destinations.Select(found => new NotificationDestination
        {
            SubscriberId = SubscriberNotificationSetting.NewTicketBroadcast,
            DestinationAddress = found.Address,
            SubscriberName = found.Name,
            DestinationType = found.Type,
        }));
        return settings;
    }

    private static string Destinations(SubscriberNotificationSetting settings) =>
        string.Join("; ", settings.Destinations.Select(destination =>
            $"{destination.SubscriberName} {destination.DestinationAddress}{(destination.DestinationType == "email" ? string.Empty : " " + destination.DestinationType)}"));
}
