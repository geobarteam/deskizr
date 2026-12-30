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
    private static readonly DatabaseStateDto s_empty = new(true, false, false, "Express Edition", true, "localhost", null, false, "Deskizr", null, null);

    private readonly IFirstRunSetupServiceDelegate _setup = Substitute.For<IFirstRunSetupServiceDelegate>();

    /// <summary>Once the API said ready, the gate does not ask again (the original removes its filter for good).</summary>
    [Fact]
    [Trait("Item", "P-024")]
    public async Task The_gate_remembers_a_ready_database()
    {
        _setup.GetStateAsync(Arg.Any<CancellationToken>()).Returns(ServiceResult.Ok(s_empty with { DatabaseExists = true, IsDatabaseReady = true }), ServiceResult.Ok(s_empty));
        var gate = new SetupGateViewModel(_setup);

        (await gate.NeedsSetupAsync(CancellationToken.None)).ShouldBeFalse();
        (await gate.NeedsSetupAsync(CancellationToken.None)).ShouldBeFalse();

        await _setup.Received(1).GetStateAsync(Arg.Any<CancellationToken>());
    }

    /// <summary>A state the API cannot give lets the page show, and the gate asks again on the next page.</summary>
    [Fact]
    [Trait("Item", "P-024")]
    public async Task The_gate_lets_the_page_show_when_the_state_cannot_be_read_and_asks_again()
    {
        _setup.GetStateAsync(Arg.Any<CancellationToken>()).Returns(ServiceResult.Failed<DatabaseStateDto>("down"), ServiceResult.Ok(s_empty));
        var gate = new SetupGateViewModel(_setup);

        (await gate.NeedsSetupAsync(CancellationToken.None)).ShouldBeFalse();
        (await gate.NeedsSetupAsync(CancellationToken.None)).ShouldBeTrue();
    }

    [Fact]
    [Trait("Item", "P-024")]
    public async Task A_failed_create_database_fails_the_page()
    {
        _setup.GetStateAsync(Arg.Any<CancellationToken>()).Returns(ServiceResult.Ok(s_empty));
        _setup.CreateDatabaseAsync(Arg.Any<CreateDatabase>(), Arg.Any<CancellationToken>()).Returns([new KeyValuePair<string, string>(string.Empty, "The database is ready: the first-run setup cannot create it again.")]);
        var page = new FirstRunSetupViewModel(_setup, Substitute.For<ICurrentUserService>());
        await page.LoadAsync();

        await Should.ThrowAsync<InvalidOperationException>(page.CreateDatabaseAsync);
        page.State.ShouldBe(s_empty);
    }

    /// <summary>A refusal that names another field beside the password is no password refusal: the page fails (DEV-41 covers the password only).</summary>
    [Fact]
    [Trait("Item", "P-024")]
    [Trait("Deviation", "DEV-41")]
    public async Task A_refusal_beside_the_password_fails_the_page()
    {
        _setup.GetStateAsync(Arg.Any<CancellationToken>()).Returns(ServiceResult.Ok(s_empty));
        _setup.CreateDatabaseAsync(Arg.Any<CreateDatabase>(), Arg.Any<CancellationToken>())
            .Returns([new KeyValuePair<string, string>("Password", "Passwords must be at least 5 characters."), new KeyValuePair<string, string>("Email", "The Email field is required.")]);
        var page = new FirstRunSetupViewModel(_setup, Substitute.For<ICurrentUserService>());
        await page.LoadAsync();

        await Should.ThrowAsync<InvalidOperationException>(page.CreateDatabaseAsync);
        page.Refusals.ShouldBeEmpty();
    }

    [Fact]
    [Trait("Item", "P-024")]
    public async Task With_the_setup_on_the_page_loads()
    {
        _setup.GetStateAsync(Arg.Any<CancellationToken>()).Returns(ServiceResult.Ok(s_empty));
        var page = new FirstRunSetupViewModel(_setup, Substitute.For<ICurrentUserService>());

        (await page.LoadAsync()).ShouldBeTrue();
    }

    [Fact]
    [Trait("Item", "P-024")]
    public async Task A_state_the_api_cannot_give_fails_the_page()
    {
        _setup.GetStateAsync(Arg.Any<CancellationToken>()).Returns(ServiceResult.Failed<DatabaseStateDto>(ServiceCalls.Unreachable));
        var page = new FirstRunSetupViewModel(_setup, Substitute.For<ICurrentUserService>());

        await Should.ThrowAsync<InvalidOperationException>(page.LoadAsync);
    }

    /// <summary>An API that cannot be reached at all (Refit's generated client throws its <c>ApiRequestException</c>) is a failure the gate and the page read, never an exception.</summary>
    [Fact]
    [Trait("Item", "P-024")]
    public async Task An_api_that_cannot_be_reached_is_a_failed_state()
    {
        var api = Substitute.For<IFirstRunSetupApi>();
        using var request = new HttpRequestMessage(HttpMethod.Get, "https://localhost:7028/api/first-run-setup");
        api.GetStateAsync(Arg.Any<CancellationToken>())
            .Returns<DatabaseStateDto>(_ => throw new Refit.ApiRequestException(request, HttpMethod.Get, new Refit.RefitSettings(), new HttpRequestException("No connection could be made")));

        var state = await new FirstRunSetupServiceDelegate(api).GetStateAsync(CancellationToken.None);

        (state.Value, state.Error).ShouldBe((null, ServiceCalls.Unreachable));
    }

    [Theory]
    [Trait("Item", "P-024")]
    [InlineData(true, "Express Edition", "LocalDb - Express Edition")]
    [InlineData(false, "Express Edition", "Express Edition")]
    [InlineData(true, null, "LocalDb - ")]
    public async Task The_server_type_names_the_edition_after_LocalDb_when_the_server_answered(bool isLocalDb, string? edition, string expected)
    {
        _setup.GetStateAsync(Arg.Any<CancellationToken>()).Returns(ServiceResult.Ok(s_empty with { IsLocalDb = isLocalDb, DbEdition = edition }));
        var page = new FirstRunSetupViewModel(_setup, Substitute.For<ICurrentUserService>());

        await page.LoadAsync();

        page.ServerType.ShouldBe(expected);
    }
}
