namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// Both applications with self-registration on (roadmap item P-006): the original's <c>ticketdesk:RegisterEnabled</c> and the port's
/// <c>TicketDesk:RegisterEnabled</c>, from their starts' <c>--register</c>.
/// </summary>
public sealed class RegistrationParityFixture : ParityFixture
{
    protected override bool RegisterEnabled => true;
}
