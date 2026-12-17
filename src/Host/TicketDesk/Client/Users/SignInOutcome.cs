namespace Deskizr.Host.TicketDesk.Client.Users;

/// <summary>What a sign-in came to.</summary>
public enum SignInOutcome
{
    SignedIn,

    /// <summary>A wrong user name or password, or a missing field: "Invalid login attempt."</summary>
    Invalid,

    LockedOut,

    /// <summary>The API could not be reached or answered something else.</summary>
    Failed,
}
