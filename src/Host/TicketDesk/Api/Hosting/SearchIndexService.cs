using Deskizr.Application.Tickets.Handlers.UpdateSearchIndex;
using Deskizr.Application.Tickets.Infrastructure;
using Deskizr.Contracts.Tickets;

namespace Deskizr.Host.TicketDesk.Api.Hosting;

/// <summary>
/// The search index's background work (roadmap item P-016, DEV-13, in place of the original's <c>QueueBackgroundWorkItem</c> of
/// <c>App_Start/Startup.Search.cs</c>): the index rebuilt from the database at start (DEV-12), then each ticket saved taken into it from the
/// queue, the tickets queued meanwhile together. A failure is logged and the work goes on, as the original's empty catch goes on.
/// </summary>
public sealed partial class SearchIndexService(IServiceScopeFactory scopes, SavedTicketsChannel queue, ILogger<SearchIndexService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await UpdateAsync(null, stoppingToken);
        while (await queue.Reader.WaitToReadAsync(stoppingToken))
        {
            var ticketIds = new HashSet<int>();
            while (queue.Reader.TryRead(out var saved))
            {
                ticketIds.UnionWith(saved);
            }

            await UpdateAsync([.. ticketIds], stoppingToken);
        }
    }

    private async Task UpdateAsync(int[]? ticketIds, CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<IUpdateSearchIndexHandler>().Handle(new UpdateSearchIndex(ticketIds), cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogFailed(logger, exception);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "The search index could not be updated.")]
    private static partial void LogFailed(ILogger logger, Exception exception);
}
