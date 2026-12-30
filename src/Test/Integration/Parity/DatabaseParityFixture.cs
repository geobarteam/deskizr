namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// Both applications on their demo data, of their own (roadmap item P-003): its tests read the database as Reset and Start leave it, and
/// every page a signed-in user opens in another group may write rows (the original keeps each user's settings), so they get a start of
/// their own and depend on no other test's cleanup.
/// </summary>
public sealed class DatabaseParityFixture : ParityFixture;
