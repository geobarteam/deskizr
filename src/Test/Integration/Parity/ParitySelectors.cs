namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// The one selector map per application (roadmap Q-3): the original's views and the port's pages may mark the same element
/// differently, so a parity test names what it looks for here, never a selector of its own.
/// </summary>
public sealed record ParitySelectors(string AboutHeading)
{
    /// <summary>The original's markup: <c>TicketDesk.Web.Client/Views/Home/About.cshtml</c>.</summary>
    private static readonly ParitySelectors Original = new(AboutHeading: "main article header h2");

    /// <summary>The port's markup.</summary>
    private static readonly ParitySelectors Port = new(AboutHeading: "main article header h2");

    public static ParitySelectors For(ParityApplication application) =>
        application == ParityApplication.Original ? Original : Port;
}
