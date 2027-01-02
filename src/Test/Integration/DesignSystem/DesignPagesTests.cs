using Deskizr.Test.Integration.Parity;
using Shouldly;

namespace Deskizr.Test.Integration.DesignSystem;

/// <summary>
/// Design rule D-10 and spec DesignSystem, The design pages test: every page of <c>_docs/design-system/pages.json</c> with an address is
/// opened, scanned, photographed and judged (<see cref="DesignPages"/>). This class opens those of the demo start; the other starts have
/// a class of their own each. On Deskizr only, under DEV-55, which replaced the original's look. The set-up makes one demo ticket due and
/// one overdue, so the lists are judged with both words (DEV-57); no demo ticket has a due date, and the clean-up takes the two away.
/// It gives a third ticket details with colours of their own, and the clean-up gives it back the text every demo ticket has.
/// </summary>
[Collection(ParityGroup.Name)]
public sealed class DesignPagesTests(ParityFixture fixture) : IAsyncLifetime
{
    /// <summary>A text as the formatted editor saves it, with colours and a background its author chose.</summary>
    private const string ColouredDetails =
        """<p>Plain, <span style="color: rgb(156, 0, 0);">dark red</span>, <b style="color: rgb(0, 49, 99); background-color: rgb(255, 255, 0);">blue on yellow</b>.</p><p><a href="http://example.com/page">A link</a></p>""";

    private static readonly DesignPageRow s_colouredTicket = new("/ticket/coloured", "/ticket/3", SignIn: true);

    public Task InitializeAsync() => DemoDatabase.ExecuteAsync(fixture, $"""
        {DemoDatabase.ForgetListSettings}
        UPDATE dbo.Tickets SET DueDate = SYSDATETIMEOFFSET() WHERE TicketId = 1;
        UPDATE dbo.Tickets SET DueDate = DATEADD(day, -3, SYSDATETIMEOFFSET()) WHERE TicketId = 2;
        UPDATE dbo.Tickets SET Details = N'{ColouredDetails}', IsHtml = 1 WHERE TicketId = 3;
        """);

    public async Task DisposeAsync()
    {
        await fixture.ClosePagesAsync();
        await DemoDatabase.ExecuteAsync(fixture, """
            UPDATE dbo.Tickets SET DueDate = NULL WHERE TicketId IN (1, 2);
            UPDATE dbo.Tickets SET Details = (SELECT Details FROM dbo.Tickets WHERE TicketId = 1), IsHtml = 0 WHERE TicketId = 3;
            """);
    }

    [Fact]
    [Trait("AC", "AC-5")]
    [Trait("AC", "AC-28")]
    [Trait("AC", "AC-36")]
    [Trait("AC", "AC-37")]
    [Trait("AC", "AC-40")]
    public async Task Every_listed_page_passes_the_scan_and_the_rules_in_light_and_dark_and_is_photographed()
    {
        var faults = await new DesignPages(fixture).FaultsAsync(DesignPageRules.Demo, s_colouredTicket);

        faults.ShouldBeEmpty();
    }

    [Fact]
    [Trait("AC", "AC-40")]
    public void Every_converted_page_is_opened_in_a_start_that_exists()
    {
        DesignPages.ListFaults().ShouldBeEmpty();
    }
}
