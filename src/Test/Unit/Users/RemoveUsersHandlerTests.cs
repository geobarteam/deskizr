using Deskizr.Application.Users.Domain;
using Deskizr.Application.Users.Handlers.RemoveUsers;
using NSubstitute;
using Shouldly;

namespace Deskizr.Test.Unit.Users;

/// <summary>P-025: "Remove Demo Data" for the users, on a fake at the handler's interface.</summary>
public sealed class RemoveUsersHandlerTests
{
    /// <summary>
    /// A missing command is refused by the handler's own guard, naming the argument (without the guard the handler would fail on a null
    /// reference instead). Aimed at the mutation run's survivor <c>RemoveUsersHandler.cs:24</c>.
    /// </summary>
    [Fact]
    [Trait("Item", "P-025")]
    public async Task A_missing_command_is_refused_naming_the_argument()
    {
        var handler = new RemoveUsersHandler(Substitute.For<IUserRepository>());

        var refused = await Should.ThrowAsync<ArgumentNullException>(() => handler.Handle(null!, CancellationToken.None));

        refused.ParamName.ShouldBe("command");
    }
}
