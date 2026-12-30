using Deskizr.Application.Users.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Deskizr.Application.Users.Infrastructure;

/// <summary><c>dbo.IdentityUserRoles</c>.</summary>
public sealed class TicketDeskUserRoleMapping : IEntityTypeConfiguration<TicketDeskUserRole>
{
    public void Configure(EntityTypeBuilder<TicketDeskUserRole> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("IdentityUserRoles", "dbo");
        builder.HasKey(userRole => new { userRole.UserId, userRole.RoleId });
        builder.HasOne<TicketDeskRole>().WithMany().HasForeignKey(userRole => userRole.RoleId);
    }
}
