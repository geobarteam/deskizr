namespace Deskizr.Application.Users.Domain;

/// <summary>A TicketDesk role (<c>dbo.IdentityRoles</c>, <c>TicketDesk.Web.Identity/Model/TicketDeskRole.cs</c>).</summary>
public sealed class TicketDeskRole
{
    /// <summary>The discriminator ASP.NET Identity 2's table per hierarchy wrote for a TicketDesk role.</summary>
    public const string RoleDiscriminator = "TicketDeskRole";

    public string Id { get; set; } = Guid.NewGuid().ToString();

    public required string Name { get; set; }

    public string? DisplayName { get; set; }

    public string? Description { get; set; }

    public string Discriminator { get; set; } = RoleDiscriminator;
}
