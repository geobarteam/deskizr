using Deskizr.Host.TicketDesk.Client.Shared;
using Microsoft.Extensions.Configuration;
using Shouldly;

namespace Deskizr.Test.Unit.Home;

/// <summary>P-001: the original's ApplicationConfig turns a setting on only for the value "true", in any case.</summary>
public sealed class TicketDeskSettingsTests
{
    [Theory]
    [Trait("Item", "P-001")]
    [InlineData("true", true)]
    [InlineData("TRUE", true)]
    [InlineData("false", false)]
    [InlineData("yes", false)]
    [InlineData(null, false)]
    public void A_setting_is_on_only_when_its_value_is_true_in_any_case(string? value, bool on)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ticketdesk:HomeEnabled"] = value, ["ticketdesk:RegisterEnabled"] = value })
            .Build();

        var settings = TicketDeskSettings.From(configuration);

        settings.ShouldBe(new TicketDeskSettings(HomeEnabled: on, RegisterEnabled: on));
    }

    [Fact]
    [Trait("Item", "P-001")]
    public void Settings_without_a_configuration_are_refused_by_name()
    {
        Should.Throw<ArgumentNullException>(() => TicketDeskSettings.From(null!)).ParamName.ShouldBe("configuration");
    }
}
