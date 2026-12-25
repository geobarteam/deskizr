namespace Deskizr.Host.TicketDesk.Api.Hosting;

/// <summary>
/// The settings under <c>TicketDesk</c> that the API's controllers and hosted services read (coding rule C-9), bound at start in
/// <c>Program.cs</c>: each is off when it is not set, as the configuration's <c>GetValue&lt;bool&gt;</c> read them before.
/// </summary>
public sealed class TicketDeskOptions
{
    public const string Section = "TicketDesk";

    /// <summary><c>TicketDesk:DemoModeEnabled</c>: the demo mode, which refuses the changes the original refuses to its demo users.</summary>
    public bool DemoModeEnabled { get; set; }

    /// <summary>
    /// <c>TicketDesk:AllowDemoModeOutsideDevelopment</c>: demo mode allowed outside the Development environment, with a warning at start
    /// (DEV-44); without it the API does not start there in demo mode.
    /// </summary>
    public bool AllowDemoModeOutsideDevelopment { get; set; }

    /// <summary><c>TicketDesk:RegisterEnabled</c>: self-registration (roadmap item P-006).</summary>
    public bool RegisterEnabled { get; set; }

    /// <summary>
    /// <c>TicketDesk:ResetDemoDataOnStartup</c>: the demo data set up again at every start, and after the demo data management's actions
    /// (roadmap item P-025, DEV-21).
    /// </summary>
    public bool ResetDemoDataOnStartup { get; set; }
}
