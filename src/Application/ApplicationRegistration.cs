using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Shared.Infrastructure;
using Deskizr.Application.Tickets.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Deskizr.Application;

public static class ApplicationRegistration
{
    /// <summary>The suffixes in use (BR-8): a class with one of them is registered, scoped, against every interface of this assembly it implements.</summary>
    private static readonly string[] s_suffixes = ["Handler", "Query", "Repository", "Gateway", "Service"];

    public static IServiceCollection AddApplication(this IServiceCollection services, Action<DbContextOptionsBuilder> dataStore)
    {
        services.AddDbContext<DataStore>(dataStore);
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<DataStore>());
        services.AddScoped<IReadOnlyDataStore>(provider => provider.GetRequiredService<DataStore>());
        services.AddSingleton<IClock, SystemClock>();

        // The user display name cache of the original's MemoryCache.Default (GetUserDisplayInfoQuery).
        services.AddMemoryCache();

        // The search index and the queue of the tickets saved, one each for the API's life (roadmap item P-016, DEV-12, DEV-13).
        services.AddSingleton<LuceneSearchIndex>();
        services.AddSingleton<SavedTicketsChannel>();

        // The queue of the events saved, for the notification queue's hosted service (roadmap item P-021).
        services.AddSingleton<SavedEventsChannel>();

        // The push notification settings' changes, for the hosted services of the queue and the delivery (roadmap item P-023).
        services.AddSingleton<NotificationSettingsSignal>();

        var assembly = typeof(ApplicationRegistration).Assembly;
        var implementations = assembly.GetTypes()
            .Where(type => type.IsClass && !type.IsAbstract && !type.IsNested)
            .Where(type => s_suffixes.Any(suffix => type.Name.EndsWith(suffix, StringComparison.Ordinal)));
        foreach (var implementation in implementations)
        {
            foreach (var contract in implementation.GetInterfaces().Where(contract => contract.Assembly == assembly))
            {
                services.AddScoped(contract, implementation);
            }
        }

        return services;
    }
}
