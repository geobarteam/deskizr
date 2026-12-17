namespace Deskizr.Test.Integration.Parity;

/// <summary>The application a parity test runs against.</summary>
public enum ParityApplication
{
    /// <summary>The port: the API and the client of this solution, started by <c>_tools/port.mjs</c> (the item gate).</summary>
    Port,

    /// <summary>The original, TicketDesk 2.5, started from its disposable copy by the reference run's scripts (the reference gate).</summary>
    Original,
}
