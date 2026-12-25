using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Users.Domain;
using Deskizr.Application.Users.Handlers.SetUpAdministrator;
using Deskizr.Contracts.Users;
using NSubstitute;
using Shouldly;

namespace Deskizr.Test.Unit.Users;

/// <summary>
/// P-024: the first-run setup's administrator on an existing user name (<c>FirstRunSetupController.cs:203-216</c>), on fakes at the handler's
/// interfaces: TdAdministrators is added only when the user does not hold it already, whatever other role they hold, and the change is saved.
/// </summary>
public sealed class SetUpAdministratorHandlerTests
{
    private static readonly TicketDeskRole s_administrators = new() { Name = SetUpAdministratorHandler.AdministratorsRole };

    private static readonly TicketDeskRole s_internalUsers = new() { Name = "TdInternalUsers" };

    private readonly IUserRepository _users = Substitute.For<IUserRepository>();

    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();

    [Fact]
    [Trait("Item", "P-024")]
    public async Task An_existing_administrator_beside_another_role_is_not_given_the_role_twice_and_is_saved()
    {
        var user = new TicketDeskUser { Id = "u-1", UserName = "admin@example.com", DisplayName = "Admin User" };
        user.Roles.Add(new TicketDeskUserRole { UserId = user.Id, RoleId = s_internalUsers.Id });
        user.Roles.Add(new TicketDeskUserRole { UserId = user.Id, RoleId = s_administrators.Id });
        _users.RolesAsync(Arg.Any<CancellationToken>()).Returns([s_administrators, s_internalUsers]);
        _users.FindByNameAsync(user.UserName, Arg.Any<CancellationToken>()).Returns(user);
        _users.FindByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);
        var handler = new SetUpAdministratorHandler(_users, Substitute.For<IPasswordHashGateway>(), _unitOfWork);

        var result = await handler.Handle(new SetUpAdministrator(user.UserName, "Setup-Pass1", "Site Owner"), CancellationToken.None);

        result.IsRight.ShouldBeTrue();
        user.Roles.Select(role => role.RoleId).ShouldBe([s_internalUsers.Id, s_administrators.Id]);
        user.DisplayName.ShouldBe("Site Owner");
        await _unitOfWork.Received(1).SaveAsync(Arg.Any<CancellationToken>());
    }
}
