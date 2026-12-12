using Microsoft.Extensions.Configuration;

namespace Deskizr.Host.TicketDesk.Client.Shared;

/// <summary>
/// The application settings the pages read, from the section <c>ticketdesk</c> of <c>wwwroot/appsettings.json</c>: the original's
/// <c>ticketdesk:HomeEnabled</c> (<c>TicketDesk.Web.Client/App_Start/ApplicationConfig.cs</c>), on only when its value is <c>true</c>, in
/// any case. Its <c>ticketdesk:RegisterEnabled</c> is the API's setting (roadmap item P-006), since the API refuses a registration while
/// it is off (DEV-9) and the client must agree with it.
/// </summary>
public sealed record TicketDeskSettings(bool HomeEnabled)
{
    public const string Section = "ticketdesk";

    public static TicketDeskSettings From(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        var section = configuration.GetSection(Section);
        return new TicketDeskSettings(IsTrue(section["HomeEnabled"]));
    }

    private static bool IsTrue(string? value) => string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);
}
