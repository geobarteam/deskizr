namespace Deskizr.Application.Users.Domain;

/// <summary>A user in a role (<c>dbo.IdentityUserRoles</c>).</summary>
public sealed class TicketDeskUserRole
{
    public required string UserId { get; set; }

    public required string RoleId { get; set; }
}
