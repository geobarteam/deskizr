using Deskizr.Application.Tickets.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Deskizr.Application.Tickets.Infrastructure;

/// <summary><c>dbo.TicketTags</c>.</summary>
public sealed class TicketTagMapping : IEntityTypeConfiguration<TicketTag>
{
    public void Configure(EntityTypeBuilder<TicketTag> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("TicketTags", "dbo");
        builder.HasKey(tag => tag.TicketTagId);
    }
}
