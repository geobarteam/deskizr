namespace Deskizr.Application.Users.Domain;

/// <summary>The sessions on the data store.</summary>
public interface ISessionRepository
{
    Task<UserSession?> FindByTokenHashAsync(string tokenHash, CancellationToken cancellationToken);

    void Add(UserSession session);
}
