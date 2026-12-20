namespace Deskizr.Test.Integration;

/// <summary>
/// The tests' wait for a condition with a time limit (the testing guideline's T-15, the architecture test BR-13): the
/// condition is asked every <c>interval</c> until it holds or <c>limit</c> has passed; never a wait for a fixed time.
/// </summary>
public static class Eventually
{
    /// <summary>The interval a wait asks its condition at, unless it names another.</summary>
    public static readonly TimeSpan DefaultInterval = TimeSpan.FromMilliseconds(100);

    /// <summary>Waits until <paramref name="condition"/> holds or <paramref name="limit"/> has passed; true when it held.</summary>
    public static async Task<bool> UntilAsync(Func<Task<bool>> condition, TimeSpan limit, TimeSpan interval)
    {
        ArgumentNullException.ThrowIfNull(condition);
        var deadline = DateTime.UtcNow + limit;
        while (!await condition())
        {
            if (DateTime.UtcNow >= deadline)
            {
                return false;
            }

            await Task.Delay(interval);
        }

        return true;
    }

    /// <inheritdoc cref="UntilAsync(Func{Task{bool}}, TimeSpan, TimeSpan)"/>
    public static Task<bool> UntilAsync(Func<Task<bool>> condition, TimeSpan limit) => UntilAsync(condition, limit, DefaultInterval);

    /// <inheritdoc cref="UntilAsync(Func{Task{bool}}, TimeSpan, TimeSpan)"/>
    public static Task<bool> UntilAsync(Func<bool> condition, TimeSpan limit) => UntilAsync(() => Task.FromResult(condition()), limit, DefaultInterval);

    /// <inheritdoc cref="UntilAsync(Func{Task{bool}}, TimeSpan, TimeSpan)"/>
    public static Task<bool> UntilAsync(Func<bool> condition, TimeSpan limit, TimeSpan interval) => UntilAsync(() => Task.FromResult(condition()), limit, interval);
}
