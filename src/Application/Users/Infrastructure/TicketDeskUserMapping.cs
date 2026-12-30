using Deskizr.Application.Users.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Deskizr.Application.Users.Infrastructure;

/// <summary><c>dbo.IdentityUsers</c> as the migration script makes it.</summary>
public sealed class TicketDeskUserMapping : IEntityTypeConfiguration<TicketDeskUser>
{
    public void Configure(EntityTypeBuilder<TicketDeskUser> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("IdentityUsers", "dbo");
        builder.HasKey(user => user.Id);
        builder.Property(user => user.LockoutEndDateUtc).HasColumnType("datetime");
        builder.HasMany(user => user.Roles).WithOne().HasForeignKey(userRole => userRole.UserId);
    }
}
