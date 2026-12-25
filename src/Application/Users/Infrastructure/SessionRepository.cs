using Deskizr.Application.Shared.Infrastructure;
using Deskizr.Application.Users.Domain;
using Microsoft.EntityFrameworkCore;

namespace Deskizr.Application.Users.Infrastructure;

/// <summary>Sessions on the data store.</summary>
public sealed class SessionRepository(DataStore store) : ISessionRepository
{
    public Task<UserSession?> FindByTokenHashAsync(string tokenHash, CancellationToken cancellationToken) =>
        store.Set<UserSession>().SingleOrDefaultAsync(session => session.TokenHash == tokenHash, cancellationToken);

    public void Add(UserSession session) => store.Add(session);
}
