namespace Deskizr.Contracts.Users;

/// <summary>The four roles of TicketDesk (<c>TicketDesk.Web.Identity/TicketDeskRoleManager.cs</c>).</summary>
public static class TicketDeskRoles
{
    public const string Administrators = "TdAdministrators";
    public const string HelpDeskUsers = "TdHelpDeskUsers";
    public const string InternalUsers = "TdInternalUsers";
    public const string PendingUsers = "TdPendingUsers";
}
