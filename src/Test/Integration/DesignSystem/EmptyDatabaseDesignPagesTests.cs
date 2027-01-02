using Deskizr.Test.Integration.Parity;
using Shouldly;

namespace Deskizr.Test.Integration.DesignSystem;

/// <summary>The design pages test (<see cref="DesignPagesTests"/>) for the pages that show on the empty database only; until a row names that start it opens none.</summary>
[Collection(EmptyDatabaseParityGroup.Name)]
public sealed class EmptyDatabaseDesignPagesTests(EmptyDatabaseParityFixture fixture) : IAsyncLifetime
{
    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => fixture.ClosePagesAsync();

    [Fact]
    [Trait("AC", "AC-28")]
    [Trait("AC", "AC-40")]
    public async Task Every_page_listed_for_this_start_passes_the_scan_and_the_rules()
    {
        var faults = await new DesignPages(fixture).FaultsAsync(DesignPageRules.EmptyDatabase);

        faults.ShouldBeEmpty();
    }
}
