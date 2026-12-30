namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// The parity tests of the demo data management share one <see cref="DemoDataParityFixture"/>; the group runs alone, as the registration
/// group does, since it starts the same application on the same addresses.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class DemoDataParityGroup : ICollectionFixture<DemoDataParityFixture>
{
    public const string Name = "Parity of the demo data management";
}
