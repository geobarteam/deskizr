using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Users.Domain;
using LanguageExt;

namespace Deskizr.Application.Users.Handlers.SignOutSession;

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
