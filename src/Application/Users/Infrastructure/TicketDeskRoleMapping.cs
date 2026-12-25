using Deskizr.Application.Users.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Deskizr.Application.Users.Infrastructure;

/// <summary><c>dbo.IdentityRoles</c>.</summary>
public sealed class TicketDeskRoleMapping : IEntityTypeConfiguration<TicketDeskRole>
{
    public void Configure(EntityTypeBuilder<TicketDeskRole> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("IdentityRoles", "dbo");
        builder.HasKey(role => role.Id);
    }
}
