using Deskizr.Application.Tickets.Handlers.UpdateSearchIndex;
using Deskizr.Application.Tickets.Infrastructure;
using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Api.Hosting;
using LanguageExt;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// P-016, DEV-13: the API's hosted service of the search index, with only its handler and its log faked. A failure of the index is logged
/// and the work goes on with the next tickets saved, as the original's empty catch goes on (written after the code, for the mutation check).
/// </summary>
public sealed class TicketDeskSearchIndexServiceTests
{
    [Fact]
    [Trait("Item", "P-016")]
    public async Task A_failed_update_is_logged_and_the_next_tickets_saved_are_still_indexed()
    {
        var handler = Substitute.For<IUpdateSearchIndexHandler>();
        var indexed = new TaskCompletionSource<int[]?>();
        handler.Handle(Arg.Is<UpdateSearchIndex>(command => command.TicketIds == null), Arg.Any<CancellationToken>())
            .Returns<Task<LanguageExt.Either<Deskizr.Application.Shared.Domain.Error, Unit>>>(_ => throw new IOException("The index's folder is gone."));
        handler.Handle(Arg.Is<UpdateSearchIndex>(command => command.TicketIds != null), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                indexed.TrySetResult(call.Arg<UpdateSearchIndex>().TicketIds);
                return Unit.Default;
            });
        await using var services = new ServiceCollection().AddSingleton(handler).BuildServiceProvider();
        var channel = new SavedTicketsChannel();
        var logger = new RecordingLogger();
        using var service = new SearchIndexService(services.GetRequiredService<IServiceScopeFactory>(), channel, logger);

        await service.StartAsync(CancellationToken.None);
        channel.Add([30]);

        (await indexed.Task.WaitAsync(TimeSpan.FromSeconds(10))).ShouldBe([30]);
        logger.Entries.ShouldBe([(LogLevel.Error, "The search index could not be updated.", "The index's folder is gone.")]);
        await service.StopAsync(CancellationToken.None);
    }

    /// <summary>The log: it keeps each entry's level, message and exception's message.</summary>
    private sealed class RecordingLogger : ILogger<SearchIndexService>
    {
        public List<(LogLevel Level, string Message, string? Exception)> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Entries.Add((logLevel, formatter(state, exception), exception?.Message));
    }
}
