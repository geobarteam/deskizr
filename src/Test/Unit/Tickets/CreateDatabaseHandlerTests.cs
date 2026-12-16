using Deskizr.Application.Tickets.Domain;
using Deskizr.Application.Tickets.Handlers.CreateDatabase;
using Deskizr.Contracts.Tickets;
using NSubstitute;
using Shouldly;

namespace Deskizr.Test.Unit.Tickets;

/// <summary>P-024: create-database's password rule at its boundary (DEV-41): the original's rule asks at least 5 characters, so 4 is refused and 5 is not.</summary>
public sealed class CreateDatabaseHandlerTests
{
    private readonly IDatabaseSetupGateway database = Substitute.For<IDatabaseSetupGateway>();

    [Theory]
    [Trait("Item", "P-024")]
    [Trait("Deviation", "DEV-41")]
    [InlineData("abcd", false)]
    [InlineData("abcde", true)]
    public async Task A_password_of_fewer_than_5_characters_is_refused_before_the_database_is_made(string password, bool created)
    {
        database.ReadStateAsync(Arg.Any<CancellationToken>()).Returns(new DatabaseState("Express Edition", true, "localhost", null, false, "Deskizr", false, 0));
        var handler = new CreateDatabaseHandler(database, Substitute.For<INotificationSettingsGateway>(), new SetupSetting(true, false, false));

        var result = await handler.Handle(new CreateDatabase { Email = "owner@example.com", Password = password, DisplayName = "Site Owner" }, CancellationToken.None);

        result.IsRight.ShouldBe(created);
        await database.Received(created ? 1 : 0).CreateAsync(Arg.Any<CancellationToken>());
    }
}
