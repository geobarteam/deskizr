namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// The parity tests of the first-run setup share one <see cref="EmptyDatabaseParityFixture"/>; the group runs alone, as the registration
/// group does, since it starts the same application on the same addresses.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class EmptyDatabaseParityGroup : ICollectionFixture<EmptyDatabaseParityFixture>
{
    public const string Name = "Parity on the empty database";
}
