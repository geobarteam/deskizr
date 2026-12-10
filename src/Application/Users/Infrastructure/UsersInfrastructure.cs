using Deskizr.Application.Shared.Infrastructure;
using Deskizr.Application.Users.Domain;
using Microsoft.AspNetCore.Identity;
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

/// <summary>Users and roles on the data store.</summary>
public sealed class UserRepository(DataStore store) : IUserRepository
{
    public async Task<IReadOnlyList<TicketDeskRole>> RolesAsync(CancellationToken cancellationToken) =>
        await store.Set<TicketDeskRole>().ToListAsync(cancellationToken);

    public Task<TicketDeskUser?> FindByIdAsync(string id, CancellationToken cancellationToken) =>
        store.Set<TicketDeskUser>().Include(user => user.Roles).SingleOrDefaultAsync(user => user.Id == id, cancellationToken);

    public Task<bool> UserNameExistsAsync(string userName, CancellationToken cancellationToken) =>
        store.Set<TicketDeskUser>().AnyAsync(user => user.UserName == userName, cancellationToken);

    public void Add(TicketDeskRole role) => store.Add(role);

    public void Add(TicketDeskUser user) => store.Add(user);
}

/// <summary>Password hashes in ASP.NET Core Identity's current format, which its sign-in verifies (roadmap item P-004).</summary>
public sealed class PasswordHashGateway : IPasswordHashGateway
{
    private static readonly PasswordHasher<object> Hasher = new();

    public string Hash(string password) => Hasher.HashPassword(new object(), password);
}
