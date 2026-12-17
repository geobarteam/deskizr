namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// The parity tests that need demo mode off share one <see cref="UploadParityFixture"/>; the group runs alone, as the registration
/// group does, since it starts the same application on the same addresses.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class UploadParityGroup : ICollectionFixture<UploadParityFixture>
{
    public const string Name = "Parity with uploads";
}
