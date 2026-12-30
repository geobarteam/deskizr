using Deskizr.Application.Tickets.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Deskizr.Application.Tickets.Infrastructure;

/// <summary><c>dbo.Tickets</c>: the created date is the database's default, the status its number.</summary>
public sealed class TicketMapping : IEntityTypeConfiguration<Ticket>
{
    public void Configure(EntityTypeBuilder<Ticket> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("Tickets", "dbo");
        builder.HasKey(ticket => ticket.TicketId);
        builder.Property(ticket => ticket.CreatedDate).HasDefaultValueSql("sysdatetimeoffset()").ValueGeneratedOnAdd();
        builder.Property(ticket => ticket.EstimatedDuration).HasPrecision(18, 2);
        builder.Property(ticket => ticket.ActualDuration).HasPrecision(18, 2);
        builder.Property<byte[]>("Version").IsRowVersion();
        builder.HasOne(ticket => ticket.Project).WithMany().HasForeignKey(ticket => ticket.ProjectId);
        builder.HasMany(ticket => ticket.TicketEvents).WithOne().HasForeignKey(ticketEvent => ticketEvent.TicketId);
        builder.HasMany(ticket => ticket.TicketTags).WithOne().HasForeignKey(tag => tag.TicketId);
        builder.HasMany(ticket => ticket.TicketSubscribers).WithOne().HasForeignKey(subscriber => subscriber.TicketId);
    }
}
