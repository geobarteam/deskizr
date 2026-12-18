namespace Deskizr.Application.Users.Domain;

/// <summary>
/// A signed-in session (DEV-6, <c>deskizr.UserSessions</c>): the API's cookie and the session token beside it both carry the token,
/// stored here only as its hash. It slides as the original's application cookie does (14 days from its last use), holds the user's
/// security stamp of its sign-in, and ends at sign-out.
/// </summary>
public sealed class UserSession
{
    /// <summary>How long a session lives after its last use: the OWIN cookie's default <c>ExpireTimeSpan</c>, sliding.</summary>
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(14);

    /// <summary>How often the last use is written: a request within a minute of the last one does not slide the session again.</summary>
    public static readonly TimeSpan SlideEvery = TimeSpan.FromMinutes(1);

    public Guid Id { get; set; }

    public required string UserId { get; set; }

    public required string TokenHash { get; set; }

    public string? SecurityStamp { get; set; }

    public bool Persistent { get; set; }

    public DateTimeOffset Created { get; set; }

    public DateTimeOffset LastUsed { get; set; }

    public DateTimeOffset Expires { get; set; }

    public DateTimeOffset? Revoked { get; set; }

    public static UserSession Start(TicketDeskUser user, string tokenHash, bool persistent, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(user);
        return new UserSession
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TokenHash = tokenHash,
            SecurityStamp = user.SecurityStamp,
            Persistent = persistent,
            Created = now,
            LastUsed = now,
            Expires = now + Lifetime,
        };
    }

    /// <summary>
    /// Valid while not signed out, not expired, and the user's security stamp is the one of the sign-in (the original validates the
    /// stamp every 30 minutes, <c>Startup.Auth.cs:44-46</c>; here on every request).
    /// </summary>
    public bool IsValidFor(TicketDeskUser user, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(user);
        return Revoked is null && Expires > now && user.Id == UserId && user.SecurityStamp == SecurityStamp;
    }

    /// <summary>Slides the session forward; true when it moved (at most once a minute).</summary>
    public bool Slide(DateTimeOffset now)
    {
        if (now - LastUsed < SlideEvery)
        {
            return false;
        }

        LastUsed = now;
        Expires = now + Lifetime;
        return true;
    }

    public void Revoke(DateTimeOffset now) => Revoked ??= now;

    /// <summary>
    /// The user signed in again after a password change (<c>AccountController.cs:73</c>, <c>SignInAsync(user, isPersistent: false)</c>):
    /// the session goes on under the user's new security stamp, for the browser session only. The user's other sessions, still on the old
    /// stamp, end.
    /// </summary>
    public void SignInAgain(TicketDeskUser user)
    {
        ArgumentNullException.ThrowIfNull(user);
        SecurityStamp = user.SecurityStamp;
        Persistent = false;
    }
}
