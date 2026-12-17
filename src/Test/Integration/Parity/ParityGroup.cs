namespace Deskizr.Test.Integration.Parity;

/// <summary>Every parity test that drives a browser shares one <see cref="ParityFixture"/>: one application started once per run.</summary>
[CollectionDefinition(Name)]
public sealed class ParityGroup : ICollectionFixture<ParityFixture>
{
    public const string Name = "Parity";
}
