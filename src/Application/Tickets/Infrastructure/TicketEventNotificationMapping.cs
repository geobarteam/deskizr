using Deskizr.Application.Tickets.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Deskizr.Application.Tickets.Infrastructure;

/// <summary>
/// <c>dbo.TicketEventNotifications</c>, keyed by the event and the subscriber; a subscriber's notifications go with the subscriber, as the
/// original's save deletes them when it removes the subscriber (roadmap item P-014).
/// </summary>
public sealed class TicketEventNotificationMapping : IEntityTypeConfiguration<TicketEventNotification>
{
    public void Configure(EntityTypeBuilder<TicketEventNotification> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("TicketEventNotifications", "dbo");
        builder.HasKey(notification => new { notification.TicketId, notification.EventId, notification.SubscriberId });
        builder.Property<byte[]>("Version").IsRowVersion();
        builder.HasOne<TicketSubscriber>().WithMany().HasForeignKey(notification => new { notification.TicketId, notification.SubscriberId })
            .OnDelete(DeleteBehavior.ClientCascade);
    }
}
