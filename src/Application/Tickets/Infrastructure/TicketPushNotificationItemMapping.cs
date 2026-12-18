using Deskizr.Application.Tickets.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Deskizr.Application.Tickets.Infrastructure;

/// <summary><c>notifications.TicketPushNotificationItems</c>, sharing its key with its item.</summary>
public sealed class TicketPushNotificationItemMapping : IEntityTypeConfiguration<TicketPushNotificationItem>
{
    public void Configure(EntityTypeBuilder<TicketPushNotificationItem> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("TicketPushNotificationItems", "notifications");
        builder.HasKey(item => item.PushNotificationItemId);
        builder.Property(item => item.PushNotificationItemId).ValueGeneratedNever();
        builder.HasOne(item => item.PushNotificationItem).WithOne().HasForeignKey<TicketPushNotificationItem>(item => item.PushNotificationItemId);
        builder.Ignore(item => item.TicketEvents);
        builder.Ignore(item => item.CanceledEvents);
    }
}
