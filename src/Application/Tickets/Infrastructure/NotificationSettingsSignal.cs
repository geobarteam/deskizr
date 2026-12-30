namespace Deskizr.Application.Tickets.Infrastructure;

/// <summary>
/// The push notification settings' changes, for the API's life (roadmap item P-023): a token that is cancelled when the settings change,
/// and a new one for the next change. The hosted services of the queue and the delivery read the settings again then, in place of the
/// original's restart after a save.
/// </summary>
public sealed class NotificationSettingsSignal : IDisposable
{
    private CancellationTokenSource _changes = new();

    /// <summary>Cancelled at the next change of the settings.</summary>
    public CancellationToken Changed => Volatile.Read(ref _changes).Token;

    public void Raise()
    {
        using var previous = Interlocked.Exchange(ref _changes, new CancellationTokenSource());
        previous.Cancel();
    }

    public void Dispose() => _changes.Dispose();
}
