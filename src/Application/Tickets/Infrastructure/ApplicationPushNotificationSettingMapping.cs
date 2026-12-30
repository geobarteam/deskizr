using Deskizr.Application.Tickets.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Deskizr.Application.Tickets.Infrastructure;

/// <summary><c>notifications.ApplicationPushNotificationSettings</c> as the migration script makes it.</summary>
public sealed class ApplicationPushNotificationSettingMapping : IEntityTypeConfiguration<ApplicationPushNotificationSetting>
{
    public void Configure(EntityTypeBuilder<ApplicationPushNotificationSetting> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("ApplicationPushNotificationSettings", "notifications");
        builder.HasKey(settings => settings.ApplicationName);
        builder.Property(settings => settings.SettingsJson).HasColumnName("PushNotificationSettingsJson");
    }
}
