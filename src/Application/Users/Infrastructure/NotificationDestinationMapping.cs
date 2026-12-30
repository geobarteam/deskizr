using Deskizr.Application.Users.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Deskizr.Application.Users.Infrastructure;

/// <summary><c>notifications.PushNotificationDestinations</c>.</summary>
public sealed class NotificationDestinationMapping : IEntityTypeConfiguration<NotificationDestination>
{
    public void Configure(EntityTypeBuilder<NotificationDestination> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("PushNotificationDestinations", "notifications");
        builder.HasKey(destination => destination.DestinationId);
    }
}
