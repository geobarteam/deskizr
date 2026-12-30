namespace Deskizr.Application.Users.Domain;

/// <summary>The gateway to session tokens: a new random token, and the hash under which a token is stored.</summary>
public interface ISessionTokenGateway
{
    string NewToken();

    string HashOf(string token);
}
