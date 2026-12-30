using Deskizr.Application.Tickets.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Deskizr.Application.Tickets.Infrastructure;

/// <summary><c>dbo.TicketEvents</c>, keyed by the ticket and its own identity.</summary>
public sealed class TicketEventMapping : IEntityTypeConfiguration<TicketEvent>
{
    public void Configure(EntityTypeBuilder<TicketEvent> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("TicketEvents", "dbo");
        builder.HasKey(ticketEvent => new { ticketEvent.TicketId, ticketEvent.EventId });
        builder.Property(ticketEvent => ticketEvent.EventId).UseIdentityColumn();
        builder.Property<byte[]>("Version").IsRowVersion();
        builder.HasMany(ticketEvent => ticketEvent.TicketEventNotifications).WithOne()
            .HasForeignKey(notification => new { notification.TicketId, notification.EventId });
    }
}
