using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Domain;
using Deskizr.Application.Tickets.Handlers.CreateDatabase;
using Deskizr.Contracts.Tickets;
using NSubstitute;
using Shouldly;

namespace Deskizr.Test.Unit.Tickets;

/// <summary>P-024: create-database's password rule at its boundary (DEV-41): the original's rule asks at least 5 characters, so 4 is refused and 5 is not.</summary>
public sealed class CreateDatabaseHandlerTests
{
    private readonly IDatabaseSetupGateway _database = Substitute.For<IDatabaseSetupGateway>();

    [Theory]
    [Trait("Item", "P-024")]
    [Trait("Deviation", "DEV-41")]
    [InlineData("abcd", false)]
    [InlineData("abcde", true)]
    public async Task A_password_of_fewer_than_5_characters_is_refused_before_the_database_is_made(string password, bool created)
    {
        _database.ReadStateAsync(Arg.Any<CancellationToken>()).Returns(new DatabaseState("Express Edition", true, "localhost", null, false, "Deskizr", false, 0));
        var handler = new CreateDatabaseHandler(_database, Substitute.For<INotificationSettingsGateway>(), new SetupSetting(true, false, false));

        var result = await handler.Handle(new CreateDatabase { Email = "owner@example.com", Password = password, DisplayName = "Site Owner" }, CancellationToken.None);

        result.IsRight.ShouldBe(created);
        await _database.Received(created ? 1 : 0).CreateAsync(Arg.Any<CancellationToken>());
    }

    /// <summary>The setup off (the original's <c>WhenSetupEnabled</c>) and a ready database (DEV-20): each refusal with its kind and the title the API answers.</summary>
    [Theory]
    [Trait("Item", "P-024")]
    [InlineData(false, false, ErrorKind.NotFound, "The first-run setup is off.")]
    [InlineData(true, true, ErrorKind.Conflict, "The database is ready: the first-run setup cannot create it again.")]
    public async Task A_setup_that_is_off_or_a_ready_database_is_refused_with_its_title(bool enabled, bool ready, ErrorKind kind, string title)
    {
        _database.ReadStateAsync(Arg.Any<CancellationToken>()).Returns(new DatabaseState("Express Edition", true, "localhost", null, false, "Deskizr", ready, ready ? 40 : 0));
        var handler = new CreateDatabaseHandler(_database, Substitute.For<INotificationSettingsGateway>(), new SetupSetting(enabled, false, false));

        var result = await handler.Handle(new CreateDatabase { Email = "owner@example.com", Password = "Setup-Pass1", DisplayName = "Site Owner" }, CancellationToken.None);

        result.Match(Right: _ => null!, Left: error => error).ShouldBe(new Error(kind, title));
        await _database.DidNotReceive().CreateAsync(Arg.Any<CancellationToken>());
    }
}
