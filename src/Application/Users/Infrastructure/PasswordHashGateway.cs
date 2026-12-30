using Deskizr.Application.Users.Domain;
using Microsoft.AspNetCore.Identity;

namespace Deskizr.Application.Users.Infrastructure;

/// <summary>
/// Password hashes in ASP.NET Core Identity's current format; its hasher also verifies ASP.NET Identity 2's version 2 hashes, which
/// it answers as needing a new hash (DEV-6).
/// </summary>
public sealed class PasswordHashGateway : IPasswordHashGateway
{
    private static readonly PasswordHasher<object> s_hasher = new();

    public string Hash(string password) => s_hasher.HashPassword(new object(), password);

    public PasswordCheck Verify(string? hash, string password) =>
        hash is null
            ? PasswordCheck.Failed
            : s_hasher.VerifyHashedPassword(new object(), hash, password) switch
            {
                PasswordVerificationResult.Success => PasswordCheck.Success,
                PasswordVerificationResult.SuccessRehashNeeded => PasswordCheck.SuccessRehashNeeded,
                _ => PasswordCheck.Failed,
            };
}
