using Deskizr.Application.Tickets.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Deskizr.Application.Tickets.Infrastructure;

/// <summary><c>dbo.TicketSubscribers</c>, keyed by the ticket and the user.</summary>
public sealed class TicketSubscriberMapping : IEntityTypeConfiguration<TicketSubscriber>
{
    public void Configure(EntityTypeBuilder<TicketSubscriber> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("TicketSubscribers", "dbo");
        builder.HasKey(subscriber => new { subscriber.TicketId, subscriber.SubscriberId });
    }
}
