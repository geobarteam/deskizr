using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Users.Domain;
using Deskizr.Contracts.Users;
using LanguageExt;

namespace Deskizr.Application.Users.Handlers.DeleteUser;

/// <summary>An administrator deletes a user (roadmap item P-020).</summary>
public interface IDeleteUserHandler
{
    /// <summary>Back to the list after the delete, or for a user who does not exist; the user's page again for one's own account.</summary>
    Task<Either<Error, UserDeletedDto>> Handle(Contracts.Users.DeleteUser command, CancellationToken cancellationToken);
}

/// <summary>
/// The original's <c>UserAdministrationController.Delete</c> (<c>TicketDesk.Web.Client/Controllers/UserAdministrationController.cs:57-86</c>):
/// the list for a user who does not exist; the signed-in administrator's own account is not deleted, and the original's message for it is
/// lost in its redirect, so the user's page shows again without one; any other user is deleted with their roles, logins and claims (the
/// schema's cascades) and the list follows. Their notification settings stay, as the original leaves them.
/// </summary>
public sealed class DeleteUserHandler(IUserRepository users, IUnitOfWork unitOfWork) : IDeleteUserHandler
{
    public async Task<Either<Error, UserDeletedDto>> Handle(Contracts.Users.DeleteUser command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var user = await users.FindByIdAsync(command.Id, cancellationToken);
        if (user is null)
        {
            return new UserDeletedDto(BackToList: true);
        }

        if (user.Id == command.CurrentUserId)
        {
            return new UserDeletedDto(BackToList: false);
        }

        users.Remove(user);
        await unitOfWork.SaveAsync(cancellationToken);
        return new UserDeletedDto(BackToList: true);
    }
}
