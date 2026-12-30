namespace Deskizr.Application.Users.Domain;

/// <summary>What checking a password says (ASP.NET Core Identity's <c>PasswordVerificationResult</c>).</summary>
public enum PasswordCheck
{
    Failed,
    Success,

    /// <summary>Right, in an older format (ASP.NET Identity 2's version 2 hash): hashed again in the current one (DEV-6).</summary>
    SuccessRehashNeeded,
}
