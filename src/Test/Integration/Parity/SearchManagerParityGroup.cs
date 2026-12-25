namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// The parity tests of the search index management share one <see cref="SearchManagerParityFixture"/> (DEV-51); the group runs alone, as the
/// registration group does, since it starts the same application on the same addresses.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class SearchManagerParityGroup : ICollectionFixture<SearchManagerParityFixture>
{
    public const string Name = "Parity of the search index management";
}
