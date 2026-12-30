using Deskizr.Application.Tickets.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Deskizr.Application.Tickets.Infrastructure;

/// <summary><c>dbo.UserSettings</c>, one row per user.</summary>
public sealed class UserSettingMapping : IEntityTypeConfiguration<UserSetting>
{
    public void Configure(EntityTypeBuilder<UserSetting> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("UserSettings", "dbo");
        builder.HasKey(setting => setting.UserId);
    }
}
