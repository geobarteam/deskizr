using Deskizr.Application.Shared.Domain;
using Microsoft.EntityFrameworkCore;

namespace Deskizr.Application.Shared.Infrastructure;

/// <summary>
/// The data store: EF Core over the schema the migration scripts made. Each module's Infrastructure maps its own entities
/// with an IEntityTypeConfiguration in this assembly, found here by convention.
/// </summary>
public sealed class DataStore(DbContextOptions<DataStore> options) : DbContext(options), IUnitOfWork, IReadOnlyDataStore
{
    public IQueryable<T> Query<T>()
        where T : class
        => Set<T>().AsNoTracking();

    Task IUnitOfWork.SaveAsync(CancellationToken cancellationToken) => SaveChangesAsync(cancellationToken);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(DataStore).Assembly);
    }
}

/// <summary>The one place that reads the system clock (BR-4). Everything else takes IClock.</summary>
public sealed class SystemClock : IClock
{
    public DateTimeOffset Now => DateTimeOffset.UtcNow;
}
