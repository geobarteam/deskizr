using Deskizr.Test.Integration.Parity;
using Shouldly;

namespace Deskizr.Test.Integration.DesignSystem;

/// <summary>The keyboard's walk (<see cref="KeyboardBrowserTests"/>) over the pages that show with registration on only.</summary>
[Collection(RegistrationParityGroup.Name)]
public sealed class RegistrationKeyboardBrowserTests(RegistrationParityFixture fixture) : IAsyncLifetime
{
    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => fixture.ClosePagesAsync();

    [Theory]
    [Trait("AC", "AC-33")]
    [InlineData(1440)]
    [InlineData(390)]
    public async Task The_keyboard_reaches_every_control_of_each_converted_page_and_shows_where_it_is(int width)
    {
        var faults = await KeyboardWalk.FaultsAsync(fixture, DesignPageRules.Registration, width);

        DesignPages.Opened(DesignPageRules.Registration).ShouldNotBeEmpty();
        faults.ShouldBeEmpty();
    }
}
