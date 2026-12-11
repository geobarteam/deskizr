using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Users.Domain;
using Deskizr.Contracts.Users;
using LanguageExt;

namespace Deskizr.Application.Users.Handlers.SignOutSession;

/// <summary>Sign-out (the original's <c>UserController.SignOut</c>, <c>UserController.cs:193-198</c>): the session ends (DEV-6).</summary>
public interface ISignOutSessionHandler
{
    Task<Either<Error, Unit>> Handle(Contracts.Users.SignOutSession command, CancellationToken cancellationToken);
}

public sealed class SignOutSessionHandler(ISessionRepository sessions, ISessionTokenGateway tokens, IClock clock, IUnitOfWork unitOfWork) : ISignOutSessionHandler
{
    public async Task<Either<Error, Unit>> Handle(Contracts.Users.SignOutSession command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var session = await sessions.FindByTokenHashAsync(tokens.HashOf(command.Token), cancellationToken);
        if (session is null)
        {
            return Error.NotFound("No such session.");
        }

        session.Revoke(clock.Now);
        await unitOfWork.SaveAsync(cancellationToken);
        return Unit.Default;
    }
}
