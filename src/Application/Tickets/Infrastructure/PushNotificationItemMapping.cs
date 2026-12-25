using Deskizr.Application.Tickets.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Deskizr.Application.Tickets.Infrastructure;

/// <summary><c>notifications.PushNotificationItems</c>.</summary>
public sealed class PushNotificationItemMapping : IEntityTypeConfiguration<PushNotificationItem>
{
    public void Configure(EntityTypeBuilder<PushNotificationItem> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("PushNotificationItems", "notifications");
        builder.HasKey(item => item.PushNotificationItemId);
    }
}
