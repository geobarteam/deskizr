namespace Deskizr.Contracts.Users;

/// <summary>
/// What the sign-in page and the layout show: the demo users' credentials when the API runs in demo mode (<c>Signin.cshtml:23-34</c>),
/// and the links to the register page when registration is on (<c>Signin.cshtml:61-65</c>, <c>_UserMenu.cshtml:38-41</c>; the original's
/// <c>ticketdesk:RegisterEnabled</c>, roadmap item P-006).
/// </summary>
public sealed record SignInOptionsDto(bool DemoMode, bool RegisterEnabled);
