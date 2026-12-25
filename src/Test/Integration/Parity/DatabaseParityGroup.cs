namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// The parity tests of the schema and the seeded data share one <see cref="DatabaseParityFixture"/>; the group runs alone, as the
/// registration group does, since it starts the same application on the same addresses.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class DatabaseParityGroup : ICollectionFixture<DatabaseParityFixture>
{
    public const string Name = "Parity of the seeded database";
}
