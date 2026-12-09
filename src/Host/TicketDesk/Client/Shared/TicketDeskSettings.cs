using Microsoft.Extensions.Configuration;

namespace Deskizr.Host.TicketDesk.Client.Shared;

/// <summary>
/// The application settings the pages read, from the section <c>ticketdesk</c> of <c>wwwroot/appsettings.json</c>: the original's
/// <c>ticketdesk:HomeEnabled</c> and <c>ticketdesk:RegisterEnabled</c> (<c>TicketDesk.Web.Client/App_Start/ApplicationConfig.cs</c>),
/// each on only when its value is <c>true</c>, in any case.
/// </summary>
public sealed record TicketDeskSettings(bool HomeEnabled, bool RegisterEnabled)
{
    public const string Section = "ticketdesk";

    public static TicketDeskSettings From(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        var section = configuration.GetSection(Section);
        return new TicketDeskSettings(IsTrue(section["HomeEnabled"]), IsTrue(section["RegisterEnabled"]));
    }

    private static bool IsTrue(string? value) => string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);
}
