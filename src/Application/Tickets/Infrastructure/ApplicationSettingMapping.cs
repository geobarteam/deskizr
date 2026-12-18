using Deskizr.Application.Tickets.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Deskizr.Application.Tickets.Infrastructure;

/// <summary><c>dbo.ApplicationSettings</c>, one row per application name.</summary>
public sealed class ApplicationSettingMapping : IEntityTypeConfiguration<ApplicationSetting>
{
    public void Configure(EntityTypeBuilder<ApplicationSetting> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("ApplicationSettings", "dbo");
        builder.HasKey(settings => settings.ApplicationName);
    }
}
