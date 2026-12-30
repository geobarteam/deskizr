using Deskizr.Application.Users.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Deskizr.Application.Users.Infrastructure;

/// <summary><c>notifications.SubscriberPushNotificationSettings</c> as the migration script makes it.</summary>
public sealed class SubscriberNotificationSettingMapping : IEntityTypeConfiguration<SubscriberNotificationSetting>
{
    public void Configure(EntityTypeBuilder<SubscriberNotificationSetting> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("SubscriberPushNotificationSettings", "notifications");
        builder.HasKey(settings => settings.SubscriberId);
        builder.HasMany(settings => settings.Destinations).WithOne().HasForeignKey(destination => destination.SubscriberId);
    }
}
