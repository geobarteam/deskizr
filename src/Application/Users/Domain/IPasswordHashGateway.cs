namespace Deskizr.Application.Users.Domain;

/// <summary>The gateway to password hashing (the hash format ASP.NET Core Identity verifies, the version 2 format included).</summary>
public interface IPasswordHashGateway
{
    string Hash(string password);

    PasswordCheck Verify(string? hash, string password);
}
