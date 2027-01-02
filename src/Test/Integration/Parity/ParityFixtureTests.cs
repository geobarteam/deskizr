using Microsoft.Playwright;
using Shouldly;

namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// The harness itself (roadmap item P-000): the pages a test opened are closed when it ends. Each open page keeps the whole client in the
/// browser's memory, about a quarter of a gigabyte: left open until the run ends, they use up the computer's and pages no longer load in time.
/// </summary>
[Collection(ParityGroup.Name)]
public sealed class ParityFixtureTests(ParityFixture fixture) : IAsyncLifetime
{
    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => fixture.ClosePagesAsync();

    [Fact]
    [Trait("Item", "P-000")]
    public async Task The_end_of_a_test_closes_every_page_it_opened_and_the_next_test_gets_a_new_one()
    {
        var anonymous = await fixture.NewPageAsync();
        var phone = await fixture.NewPageAsync(new BrowserNewContextOptions { ViewportSize = new ViewportSize { Width = 390, Height = 844 } });

        await fixture.ClosePagesAsync();

        (anonymous.IsClosed, phone.IsClosed).ShouldBe((true, true));
        (await fixture.NewPageAsync()).IsClosed.ShouldBeFalse();
    }
}
