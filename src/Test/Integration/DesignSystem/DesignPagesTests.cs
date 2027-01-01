using Deskizr.Test.Integration.Parity;
using Shouldly;

namespace Deskizr.Test.Integration.DesignSystem;

/// <summary>
/// Design rule D-10 and spec DesignSystem, The design pages test: every page of <c>_docs/design-system/pages.json</c> with an address is
/// opened, scanned, photographed and judged (<see cref="DesignPages"/>). This class opens those of the demo start; the other starts have
/// a class of their own each. On Deskizr only, under DEV-55, which replaced the original's look.
/// </summary>
[Collection(ParityGroup.Name)]
public sealed class DesignPagesTests(ParityFixture fixture)
{
    [Fact]
    [Trait("AC", "AC-5")]
    [Trait("AC", "AC-28")]
    [Trait("AC", "AC-36")]
    [Trait("AC", "AC-37")]
    [Trait("AC", "AC-40")]
    public async Task Every_listed_page_passes_the_scan_and_the_rules_in_light_and_dark_and_is_photographed()
    {
        var faults = await new DesignPages(fixture).FaultsAsync(DesignPageRules.Demo);

        faults.ShouldBeEmpty();
    }

    [Fact]
    [Trait("AC", "AC-40")]
    public void Every_converted_page_is_opened_in_a_start_that_exists()
    {
        DesignPages.ListFaults().ShouldBeEmpty();
    }
}
