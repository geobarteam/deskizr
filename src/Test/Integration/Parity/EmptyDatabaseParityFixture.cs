namespace Deskizr.Test.Integration.Parity;

/// <summary>Both applications on the empty database (roadmap item P-024): their first-run setup.</summary>
public sealed class EmptyDatabaseParityFixture : ParityFixture
{
    protected override bool EmptyDatabase => true;
}
