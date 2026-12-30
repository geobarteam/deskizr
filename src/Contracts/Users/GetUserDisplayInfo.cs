namespace Deskizr.Contracts.Users;

/// <summary>
/// The API's own query (roadmap item P-008): every user's id, e-mail address and display name, as the original's
/// <c>UserDisplayInfoCache</c> keeps them (<c>TicketDesk.Web.Identity/Model/UserDisplayInfoCache.cs</c>).
/// </summary>
public sealed record GetUserDisplayInfo;
