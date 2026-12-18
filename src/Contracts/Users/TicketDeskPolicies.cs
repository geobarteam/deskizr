namespace Deskizr.Contracts.Users;

/// <summary>
/// The role lists of the original's <c>TdAuthorize</c> attributes, one policy each, for the API's controllers and the client's pages:
/// any signed-in user (<c>AccountController</c>, <c>UserController</c>), the ticket users (<c>TicketController</c>,
/// <c>TicketCenterController</c>, <c>TicketActivityController</c>, <c>SearchController</c>, <c>FileController</c>,
/// <c>AutoCompleteController</c>) and the administrators (the controllers under <c>/admin</c>).
/// </summary>
public static class TicketDeskPolicies
{
    public const string SignedIn = "SignedIn";
    public const string TicketUsers = "TicketUsers";
    public const string Administrators = "Administrators";

    /// <summary>The roles each policy allows; a policy without roles allows every signed-in user.</summary>
    public static IReadOnlyDictionary<string, IReadOnlyList<string>> Roles { get; } = new Dictionary<string, IReadOnlyList<string>>
    {
        [SignedIn] = [],
        [TicketUsers] = [TicketDeskRoles.InternalUsers, TicketDeskRoles.HelpDeskUsers, TicketDeskRoles.Administrators],
        [Administrators] = [TicketDeskRoles.Administrators],
    };

    /// <summary>True when a user in <paramref name="userRoles"/> meets <paramref name="policy"/>.</summary>
    public static bool Allows(string policy, IEnumerable<string> userRoles)
    {
        var required = Roles[policy];
        return required.Count == 0 || userRoles.Any(required.Contains);
    }
}
