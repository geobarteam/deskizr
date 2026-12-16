using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client.Shared.Services;
using Deskizr.Host.TicketDesk.Client.Tickets;
using Deskizr.Host.TicketDesk.Client.Users;
using NSubstitute;
using Shouldly;

namespace Deskizr.Test.Unit.Tickets;

/// <summary>P-024: the first-run setup's view models on fakes at their service delegate: the gate's memory of a ready database, and the page's failures.</summary>
public sealed class FirstRunSetupViewModelTests
{
    private static readonly DatabaseStateDto Empty = new(true, false, false, "Express Edition", true, "localhost", null, false, "Deskizr", null, null);

    private readonly IFirstRunSetupServiceDelegate setup = Substitute.For<IFirstRunSetupServiceDelegate>();

    /// <summary>Once the API said ready, the gate does not ask again (the original removes its filter for good).</summary>
    [Fact]
    [Trait("Item", "P-024")]
    public async Task The_gate_remembers_a_ready_database()
    {
        setup.GetStateAsync(Arg.Any<CancellationToken>()).Returns(ServiceResult.Ok(Empty with { DatabaseExists = true, IsDatabaseReady = true }), ServiceResult.Ok(Empty));
        var gate = new SetupGateViewModel(setup);

        (await gate.NeedsSetupAsync(CancellationToken.None)).ShouldBeFalse();
        (await gate.NeedsSetupAsync(CancellationToken.None)).ShouldBeFalse();

        await setup.Received(1).GetStateAsync(Arg.Any<CancellationToken>());
    }

    /// <summary>A state the API cannot give lets the page show, and the gate asks again on the next page.</summary>
    [Fact]
    [Trait("Item", "P-024")]
    public async Task The_gate_lets_the_page_show_when_the_state_cannot_be_read_and_asks_again()
    {
        setup.GetStateAsync(Arg.Any<CancellationToken>()).Returns(ServiceResult.Failed<DatabaseStateDto>("down"), ServiceResult.Ok(Empty));
        var gate = new SetupGateViewModel(setup);

        (await gate.NeedsSetupAsync(CancellationToken.None)).ShouldBeFalse();
        (await gate.NeedsSetupAsync(CancellationToken.None)).ShouldBeTrue();
    }

    [Fact]
    [Trait("Item", "P-024")]
    public async Task A_failed_create_database_fails_the_page()
    {
        setup.GetStateAsync(Arg.Any<CancellationToken>()).Returns(ServiceResult.Ok(Empty));
        setup.CreateDatabaseAsync(Arg.Any<CreateDatabase>(), Arg.Any<CancellationToken>()).Returns([new KeyValuePair<string, string>(string.Empty, "The database is ready: the first-run setup cannot create it again.")]);
        var page = new FirstRunSetupViewModel(setup, Substitute.For<ICurrentUserService>());
        await page.LoadAsync();

        await Should.ThrowAsync<InvalidOperationException>(page.CreateDatabaseAsync);
        page.State.ShouldBe(Empty);
    }

    [Theory]
    [Trait("Item", "P-024")]
    [InlineData(true, "Express Edition", "LocalDb - Express Edition")]
    [InlineData(false, "Express Edition", "Express Edition")]
    [InlineData(true, null, "LocalDb - ")]
    public async Task The_server_type_names_the_edition_after_LocalDb_when_the_server_answered(bool isLocalDb, string? edition, string expected)
    {
        setup.GetStateAsync(Arg.Any<CancellationToken>()).Returns(ServiceResult.Ok(Empty with { IsLocalDb = isLocalDb, DbEdition = edition }));
        var page = new FirstRunSetupViewModel(setup, Substitute.For<ICurrentUserService>());

        await page.LoadAsync();

        page.ServerType.ShouldBe(expected);
    }
}
