namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// The parity tests that need registration on share one <see cref="RegistrationParityFixture"/>. The group runs alone, after the
/// <see cref="ParityGroup"/> stopped its application, since both start the same application on the same addresses.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class RegistrationParityGroup : ICollectionFixture<RegistrationParityFixture>
{
    public const string Name = "Parity with registration";
}
