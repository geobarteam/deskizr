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
    private static readonly TicketDeskRole Administrators = new() { Name = SetUpAdministratorHandler.AdministratorsRole };

    private static readonly TicketDeskRole InternalUsers = new() { Name = "TdInternalUsers" };

    private readonly IUserRepository users = Substitute.For<IUserRepository>();

    private readonly IUnitOfWork unitOfWork = Substitute.For<IUnitOfWork>();

    [Fact]
    [Trait("Item", "P-024")]
    public async Task An_existing_administrator_beside_another_role_is_not_given_the_role_twice_and_is_saved()
    {
        var user = new TicketDeskUser { Id = "u-1", UserName = "admin@example.com", DisplayName = "Admin User" };
        user.Roles.Add(new TicketDeskUserRole { UserId = user.Id, RoleId = InternalUsers.Id });
        user.Roles.Add(new TicketDeskUserRole { UserId = user.Id, RoleId = Administrators.Id });
        users.RolesAsync(Arg.Any<CancellationToken>()).Returns([Administrators, InternalUsers]);
        users.FindByNameAsync(user.UserName, Arg.Any<CancellationToken>()).Returns(user);
        users.FindByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);
        var handler = new SetUpAdministratorHandler(users, Substitute.For<IPasswordHashGateway>(), unitOfWork);

        var result = await handler.Handle(new SetUpAdministrator(user.UserName, "Setup-Pass1", "Site Owner"), CancellationToken.None);

        result.IsRight.ShouldBeTrue();
        user.Roles.Select(role => role.RoleId).ShouldBe([InternalUsers.Id, Administrators.Id]);
        user.DisplayName.ShouldBe("Site Owner");
        await unitOfWork.Received(1).SaveAsync(Arg.Any<CancellationToken>());
    }
}
